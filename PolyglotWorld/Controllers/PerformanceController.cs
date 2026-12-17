using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

/// <summary>
/// Learner performance for educators. An educator only sees the quiz attempts made on
/// lessons of his or her OWN courses; an admin sees every course.
/// </summary>
[Authorize(Roles = "Admin,Educator")]
public class PerformanceController : Controller
{
    private const int PassPercent = 60;   // same rule as LearnController

    private readonly AppDbContext _db;

    public PerformanceController(AppDbContext db) => _db = db;

    private int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    private bool IsAdmin => User.IsInRole("Admin");

    private sealed record AttemptRow(int UserId, int LessonId, int Score, int Total, int Xp, DateTime At);
    private sealed record LessonInfo(int Id, int CourseId, string Title, int OrderNo, int QuestionCount);

    private static int Pct(int score, int total) => total <= 0 ? 0 : (int)Math.Round(score * 100.0 / total);
    private static bool Passed(AttemptRow a) => a.Total > 0 && a.Score * 100 >= PassPercent * a.Total;
    // a lesson counts as passed only when the WHOLE lesson quiz was taken (same as the learner side)
    private static bool PassedFull(AttemptRow a, LessonInfo l) => a.Total == l.QuestionCount && Passed(a);

    private static string StatusOf(int avgPercent, DateTime lastActiveUtc)
    {
        if (avgPercent < PassPercent) return "NeedsHelp";
        if ((DateTime.UtcNow - lastActiveUtc).TotalDays > 7) return "Inactive";
        return avgPercent >= 80 ? "Excellent" : "Good";
    }

    private static readonly JsonSerializerOptions CamelCase = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    // ---------------- pages ----------------
    public async Task<IActionResult> Index(int? courseId, string? q, string? sort)
    {
        return View(await BuildAsync(courseId, q, sort));
    }

    /// <summary>Printable A4 summary report (same style as the admin statistics report).</summary>
    public async Task<IActionResult> Report(int? courseId)
    {
        return View(await BuildAsync(courseId, null, "avg_high"));
    }

    public async Task<IActionResult> Learner(int id, int? courseId)
    {
        var learner = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.Role == UserRole.Learner);
        if (learner == null) return NotFound();

        var (courses, cid, lessons) = await LoadScopeAsync(courseId);
        var lessonById = lessons.ToDictionary(l => l.Id);
        var lessonIds = lessonById.Keys.ToList();
        var courseTitle = courses.ToDictionary(c => c.Id, c => c.Title);

        var attempts = (await _db.QuizAttempts
                .Where(a => a.UserId == id && lessonIds.Contains(a.LessonId) && a.TotalQuestions > 0)
                .Select(a => new { a.LessonId, a.Score, a.TotalQuestions, a.XpEarned, a.AttemptedAt })
                .ToListAsync())
            .Select(a => new AttemptRow(id, a.LessonId, a.Score, a.TotalQuestions, a.XpEarned, a.AttemptedAt))
            .OrderBy(a => a.At).ToList();

        // an educator may not look at a learner who never touched his or her courses
        if (!attempts.Any() && !IsAdmin) return NotFound();

        var vm = new LearnerDetailViewModel
        {
            Learner = learner,
            Courses = courses.Select(c => new CourseOption { Id = c.Id, Title = c.Title }).ToList(),
            CourseId = cid,
            Attempts = attempts.Count,
            XpInCourses = attempts.Sum(a => a.Xp)
        };

        if (attempts.Any())
        {
            vm.AvgPercent = (int)Math.Round(attempts.Average(a => a.Score * 100.0 / a.Total));
            vm.BestPercent = attempts.Max(a => Pct(a.Score, a.Total));
            vm.LastActive = attempts.Max(a => a.At).ToLocalTime();
            vm.Status = StatusOf(vm.AvgPercent, attempts.Max(a => a.At));
        }

        // progress per course (only courses the learner has tried)
        foreach (var c in courses.Where(c => cid == null || c.Id == cid))
        {
            var courseAttempts = attempts.Where(a => lessonById[a.LessonId].CourseId == c.Id).ToList();
            if (!courseAttempts.Any()) continue;

            var graded = lessons.Where(l => l.CourseId == c.Id && l.QuestionCount > 0).ToList();
            vm.Progress.Add(new CourseProgressRow
            {
                CourseTitle = c.Title,
                TotalLessons = graded.Count,
                LessonsPassed = graded.Count(l => courseAttempts.Any(a => a.LessonId == l.Id && PassedFull(a, l))),
                Attempts = courseAttempts.Count,
                AvgPercent = (int)Math.Round(courseAttempts.Average(a => a.Score * 100.0 / a.Total))
            });
        }

        vm.History = attempts.OrderByDescending(a => a.At).Take(50).Select(a =>
        {
            var l = lessonById[a.LessonId];
            return new AttemptHistoryRow
            {
                At = a.At.ToLocalTime(),
                CourseTitle = courseTitle.GetValueOrDefault(l.CourseId, ""),
                LessonTitle = l.Title,
                Score = a.Score,
                Total = a.Total,
                Percent = Pct(a.Score, a.Total),
                Xp = a.Xp,
                Passed = Passed(a)
            };
        }).ToList();

        var recent = attempts.Skip(Math.Max(0, attempts.Count - 15)).ToList();
        vm.ChartsJson = JsonSerializer.Serialize(new
        {
            trend = new
            {
                labels = recent.Select(a => a.At.ToLocalTime().ToString("dd MMM")),
                values = recent.Select(a => Pct(a.Score, a.Total))
            }
        }, CamelCase);

        return View(vm);
    }

    /// <summary>Download the learner table as a CSV file (opens in Excel).</summary>
    public async Task<IActionResult> Export(int? courseId)
    {
        var vm = await BuildAsync(courseId, null, "name");

        static string Csv(string? s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";

        var sb = new StringBuilder();
        sb.AppendLine("Learner,Level,Attempts,Average %,Best %,Lessons passed,Total lessons,XP,Last active,Status");
        foreach (var r in vm.Learners)
        {
            sb.AppendLine(string.Join(",",
                Csv(r.Username), r.Level, r.Attempts, r.AvgPercent, r.BestPercent,
                r.LessonsPassed, r.TotalLessons, r.Xp,
                Csv(r.LastActive.ToString("yyyy-MM-dd HH:mm")), Csv(PerformanceUi.BadgeText(r.Status))));
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", $"learner-performance-{DateTime.Now:yyyyMMdd}.csv");
    }

    // ---------------- helpers ----------------

    /// <summary>The courses this person may look at, and the lessons inside the chosen scope.</summary>
    private async Task<(List<Course> Courses, int? CourseId, List<LessonInfo> Lessons)> LoadScopeAsync(int? courseId)
    {
        var query = IsAdmin ? _db.Courses : _db.Courses.Where(c => c.CreatedByUserId == CurrentUserId);
        var courses = await query.OrderBy(c => c.Title).ToListAsync();

        if (courseId != null && courses.All(c => c.Id != courseId)) courseId = null;
        var ids = courses.Where(c => courseId == null || c.Id == courseId).Select(c => c.Id).ToList();

        var lessons = (await _db.Lessons.Where(l => ids.Contains(l.CourseId))
                .Select(l => new { l.Id, l.CourseId, l.Title, l.OrderNo, Count = l.Questions.Count })
                .ToListAsync())
            .Select(l => new LessonInfo(l.Id, l.CourseId, l.Title, l.OrderNo, l.Count))
            .ToList();

        return (courses, courseId, lessons);
    }

    private async Task<PerformanceViewModel> BuildAsync(int? courseId, string? search, string? sort)
    {
        var (courses, cid, lessons) = await LoadScopeAsync(courseId);
        var lessonIds = lessons.Select(l => l.Id).ToList();
        var courseTitle = courses.ToDictionary(c => c.Id, c => c.Title);

        var attempts = (await _db.QuizAttempts
                .Where(a => lessonIds.Contains(a.LessonId) && a.TotalQuestions > 0)
                .Select(a => new { a.UserId, a.LessonId, a.Score, a.TotalQuestions, a.XpEarned, a.AttemptedAt })
                .ToListAsync())
            .Select(a => new AttemptRow(a.UserId, a.LessonId, a.Score, a.TotalQuestions, a.XpEarned, a.AttemptedAt))
            .ToList();

        var userIds = attempts.Select(a => a.UserId).Distinct().ToList();
        var users = await _db.Users.Where(u => userIds.Contains(u.Id)).ToListAsync();
        var graded = lessons.Where(l => l.QuestionCount > 0).ToList();

        // ----- one row per learner -----
        var rows = new List<LearnerPerformanceRow>();
        foreach (var u in users)
        {
            var mine = attempts.Where(a => a.UserId == u.Id).ToList();
            var avg = (int)Math.Round(mine.Average(a => a.Score * 100.0 / a.Total));
            var last = mine.Max(a => a.At);

            rows.Add(new LearnerPerformanceRow
            {
                UserId = u.Id,
                Username = u.Username,
                Level = u.Level,
                Attempts = mine.Count,
                AvgPercent = avg,
                BestPercent = mine.Max(a => Pct(a.Score, a.Total)),
                LessonsPassed = graded.Count(l => mine.Any(a => a.LessonId == l.Id && PassedFull(a, l))),
                TotalLessons = graded.Count,
                Xp = mine.Sum(a => a.Xp),
                LastActive = last.ToLocalTime(),
                Status = StatusOf(avg, last)
            });
        }

        // ----- numbers at the top (before the search filter) -----
        var weekAgo = DateTime.UtcNow.AddDays(-7);
        var vm = new PerformanceViewModel
        {
            Courses = courses.Select(c => new CourseOption { Id = c.Id, Title = c.Title }).ToList(),
            CourseId = cid,
            Search = search,
            LearnerCount = rows.Count,
            AttemptCount = attempts.Count,
            AvgPercent = attempts.Any() ? (int)Math.Round(attempts.Average(a => a.Score * 100.0 / a.Total)) : 0,
            PassRatePercent = attempts.Any() ? (int)Math.Round(attempts.Count(Passed) * 100.0 / attempts.Count) : 0,
            ActiveLearners7Days = attempts.Where(a => a.At >= weekAgo).Select(a => a.UserId).Distinct().Count(),
            NeedAttentionCount = rows.Count(r => r.Status == "NeedsHelp" || r.Status == "Inactive"),

            // details for the printed summary report
            ScopeLabel = cid == null ? (IsAdmin ? "All courses" : "All my courses") : courseTitle.GetValueOrDefault(cid.Value, ""),
            CourseCount = cid == null ? courses.Count : 1,
            GradedLessonCount = graded.Count,
            ReportNo = $"PERF-{DateTime.Now:yyyyMMdd-HHmm}",
            GeneratedBy = User.Identity?.Name ?? (IsAdmin ? "Administrator" : "Educator"),
            GeneratedByRole = IsAdmin ? "Administrator" : "Educator",
            GeneratedAt = DateTime.Now
        };

        // ----- search + sort -----
        IEnumerable<LearnerPerformanceRow> shown = rows;
        if (!string.IsNullOrWhiteSpace(search))
            shown = shown.Where(r => r.Username.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase));

        vm.Sort = sort ?? "recent";
        shown = vm.Sort switch
        {
            "name" => shown.OrderBy(r => r.Username),
            "avg_low" => shown.OrderBy(r => r.AvgPercent),
            "avg_high" => shown.OrderByDescending(r => r.AvgPercent),
            "attempts" => shown.OrderByDescending(r => r.Attempts),
            _ => shown.OrderByDescending(r => r.LastActive)
        };
        vm.Learners = shown.ToList();

        // ----- one row per lesson -----
        vm.Lessons = lessons
            .OrderBy(l => courseTitle.GetValueOrDefault(l.CourseId, "")).ThenBy(l => l.OrderNo)
            .Select(l =>
            {
                var la = attempts.Where(a => a.LessonId == l.Id).ToList();
                var learnerIds = la.Select(a => a.UserId).Distinct().ToList();
                return new LessonPerformanceRow
                {
                    CourseTitle = courseTitle.GetValueOrDefault(l.CourseId, ""),
                    Title = l.Title,
                    Attempts = la.Count,
                    Learners = learnerIds.Count,
                    AvgPercent = la.Any() ? (int)Math.Round(la.Average(a => a.Score * 100.0 / a.Total)) : null,
                    PassRatePercent = learnerIds.Any()
                        ? (int)Math.Round(learnerIds.Count(uid => la.Any(a => a.UserId == uid && Passed(a))) * 100.0 / learnerIds.Count)
                        : null
                };
            }).ToList();

        // ----- charts -----
        var today = DateTime.Now.Date;
        var days = Enumerable.Range(0, 14).Select(i => today.AddDays(-(13 - i))).ToList();
        var lessonBars = vm.Lessons.Where(l => l.AvgPercent != null).Take(12).ToList();

        vm.ChartsJson = JsonSerializer.Serialize(new
        {
            activity = new
            {
                labels = days.Select(d => d.ToString("dd MMM")),
                attempts = days.Select(d => attempts.Count(a => a.At.ToLocalTime().Date == d)),
                activeLearners = days.Select(d => attempts.Where(a => a.At.ToLocalTime().Date == d).Select(a => a.UserId).Distinct().Count())
            },
            distribution = new
            {
                labels = new[] { "Below 40%", "40-59%", "60-79%", "80-100%" },
                values = new[]
                {
                    rows.Count(r => r.AvgPercent < 40),
                    rows.Count(r => r.AvgPercent >= 40 && r.AvgPercent < 60),
                    rows.Count(r => r.AvgPercent >= 60 && r.AvgPercent < 80),
                    rows.Count(r => r.AvgPercent >= 80)
                }
            },
            lessons = new
            {
                labels = lessonBars.Select(l => l.Title.Length > 22 ? l.Title[..22] + "…" : l.Title),
                values = lessonBars.Select(l => l.AvgPercent ?? 0)
            }
        }, CamelCase);

        return vm;
    }
}
