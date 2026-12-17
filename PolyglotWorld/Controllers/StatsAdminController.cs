using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.Services;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

/// <summary>Monthly numbers and charts about the whole site (admin only).</summary>
[Authorize(Roles = "Admin")]
public class StatsAdminController : Controller
{
    private readonly AppDbContext _db;

    public StatsAdminController(AppDbContext db) => _db = db;

    // month = "2026-11" (from the month picker). Empty = the current month.
    public async Task<IActionResult> Index(string? month) => View(await BuildAsync(month));

    // the printable report (A4, two pages)
    public async Task<IActionResult> Report(string? month) => View(await BuildAsync(month));

    private async Task<StatsViewModel> BuildAsync(string? month)
    {
        var inv = CultureInfo.InvariantCulture;

        // ----- which month? -----
        var now = DateTime.Now;
        var thisMonth = new DateTime(now.Year, now.Month, 1);
        var selected = thisMonth;
        if (!string.IsNullOrWhiteSpace(month) &&
            DateTime.TryParseExact(month, "yyyy-MM", inv, DateTimeStyles.None, out var parsed))
            selected = new DateTime(parsed.Year, parsed.Month, 1);
        if (selected > thisMonth) selected = thisMonth;
        if (selected.Year < 2020) selected = new DateTime(2020, 1, 1);

        var prevMonth = selected.AddMonths(-1);
        var months = Enumerable.Range(0, 12).Select(i => selected.AddMonths(-(11 - i))).ToList();

        // the database keeps UTC time, the report is in local time
        var windowStart = months[0].ToUniversalTime();
        var s0 = selected.ToUniversalTime();
        var e0 = selected.AddMonths(1).ToUniversalTime();
        var s1 = prevMonth.ToUniversalTime();
        var e1 = s0;

        static int Key(DateTime utc) { var l = utc.ToLocalTime(); return l.Year * 100 + l.Month; }
        var selectedKey = selected.Year * 100 + selected.Month;

        // ----- raw rows of the last 12 months (small tables, so we count them in memory by local date) -----
        var joined = await _db.Users.NotDeleted().Where(u => u.CreatedAt >= windowStart && u.CreatedAt < e0)
            .Select(u => u.CreatedAt).ToListAsync();

        var attempts = await _db.QuizAttempts.Where(a => a.AttemptedAt >= windowStart && a.AttemptedAt < e0)
            .Select(a => new
            {
                a.AttemptedAt,
                a.UserId,
                a.XpEarned,
                Course = a.Lesson!.Course!.Title,
                Language = a.Lesson!.Course!.Language!.Name
            }).ToListAsync();

        var purchases = await _db.Subscriptions
            .Where(s => s.Source == "Purchase" && s.CreatedAt >= windowStart && s.CreatedAt < e0)
            .Select(s => new { s.CreatedAt, s.AmountPaid }).ToListAsync();

        // ----- one row per month (last 12 months) -----
        var monthly = months.Select(m =>
        {
            var key = m.Year * 100 + m.Month;
            var att = attempts.Where(a => Key(a.AttemptedAt) == key).ToList();
            var buys = purchases.Where(p => Key(p.CreatedAt) == key).ToList();
            return new MonthlyRow
            {
                Label = m.ToString("MMM yyyy", inv),
                IsSelected = m == selected,
                NewUsers = joined.Count(j => Key(j) == key),
                ActiveLearners = att.Select(a => a.UserId).Distinct().Count(),
                Quizzes = att.Count,
                Xp = att.Sum(a => (long)a.XpEarned),
                Purchases = buys.Count,
                Revenue = buys.Sum(p => p.AmountPaid)
            };
        }).ToList();
        var cur = monthly[^1];
        var prev = monthly[^2];

        // ----- the other numbers: chosen month and the month before -----
        async Task<(int Cur, int Prev)> TwoMonths(Func<DateTime, DateTime, Task<int>> count) =>
            (await count(s0, e0), await count(s1, e1));

        var posts = await TwoMonths((a, b) => _db.Posts.CountAsync(p => p.CreatedAt >= a && p.CreatedAt < b));
        var comments = await TwoMonths((a, b) => _db.Comments.CountAsync(c => c.CreatedAt >= a && c.CreatedAt < b));
        var messages = await TwoMonths((a, b) => _db.Messages.CountAsync(m => m.SentAt >= a && m.SentAt < b));
        var calls = await TwoMonths((a, b) => _db.CallRooms.CountAsync(r => r.CreatedAt >= a && r.CreatedAt < b));
        var tickets = await TwoMonths((a, b) => _db.SupportTickets.CountAsync(t => t.CreatedAt >= a && t.CreatedAt < b));
        var reports = await TwoMonths((a, b) => _db.Reports.CountAsync(r => r.CreatedAt >= a && r.CreatedAt < b));

        MetricRow Row(string label, string icon, decimal current, decimal previous, bool money = false)
        {
            string Fmt(decimal v) => money ? "RM " + v.ToString("N2", inv) : v.ToString("N0", inv);

            string change, trend;
            if (previous == 0)
            {
                change = current == 0 ? "-" : "new";
                trend = current == 0 ? "same" : "up";
            }
            else
            {
                var pct = (current - previous) / previous * 100m;
                change = (pct > 0 ? "+" : "") + pct.ToString("0.#", inv) + "%";
                trend = pct > 0 ? "up" : pct < 0 ? "down" : "same";
            }
            return new MetricRow { Label = label, Icon = icon, CurrentText = Fmt(current), PreviousText = Fmt(previous), ChangeText = change, Trend = trend };
        }

        var metrics = new List<MetricRow>
        {
            Row("New registrations", "👥", cur.NewUsers, prev.NewUsers),
            Row("Active learners", "🎯", cur.ActiveLearners, prev.ActiveLearners),
            Row("Quizzes taken", "📝", cur.Quizzes, prev.Quizzes),
            Row("XP earned", "✨", cur.Xp, prev.Xp),
            Row("VIP purchases", "👑", cur.Purchases, prev.Purchases),
            Row("VIP revenue", "💰", cur.Revenue, prev.Revenue, money: true),
            Row("Community posts", "📰", posts.Cur, posts.Prev),
            Row("Comments", "💬", comments.Cur, comments.Prev),
            Row("Private messages", "✉️", messages.Cur, messages.Prev),
            Row("Call rooms created", "📞", calls.Cur, calls.Prev),
            Row("Support tickets received", "🎧", tickets.Cur, tickets.Prev),
            Row("Reports filed", "🚩", reports.Cur, reports.Prev)
        };

        // ----- charts -----
        var days = Enumerable.Range(0, DateTime.DaysInMonth(selected.Year, selected.Month)).Select(i => selected.AddDays(i)).ToList();
        var attemptsThisMonth = attempts.Where(a => Key(a.AttemptedAt) == selectedKey).ToList();

        var languages = attemptsThisMonth.GroupBy(a => a.Language)
            .Select(g => new { Name = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count).Take(8).ToList();
        var courses = attemptsThisMonth.GroupBy(a => a.Course)
            .Select(g => new { Name = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count).Take(5).ToList();

        var roleCounts = await _db.Users.NotDeleted().GroupBy(u => u.Role).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        int RoleCount(UserRole r) => roleCounts.FirstOrDefault(x => x.Key == r)?.Count ?? 0;

        var charts = new
        {
            daily = new
            {
                labels = days.Select(d => d.ToString("d MMM", inv)),
                newUsers = days.Select(d => joined.Count(j => j.ToLocalTime().Date == d)),
                attempts = days.Select(d => attemptsThisMonth.Count(a => a.AttemptedAt.ToLocalTime().Date == d)),
                activeLearners = days.Select(d => attemptsThisMonth.Where(a => a.AttemptedAt.ToLocalTime().Date == d).Select(a => a.UserId).Distinct().Count())
            },
            monthly = new
            {
                labels = monthly.Select(m => m.Label),
                newUsers = monthly.Select(m => m.NewUsers),
                quizzes = monthly.Select(m => m.Quizzes),
                activeLearners = monthly.Select(m => m.ActiveLearners),
                revenue = monthly.Select(m => m.Revenue)
            },
            roles = new { labels = new[] { "Learners", "Educators", "Admins" }, values = new[] { RoleCount(UserRole.Learner), RoleCount(UserRole.Educator), RoleCount(UserRole.Admin) } },
            languages = new { labels = languages.Select(x => x.Name), values = languages.Select(x => x.Count) },
            courses = new { labels = courses.Select(x => x.Name), values = courses.Select(x => x.Count) }
        };

        // ----- top learners of the month (by XP earned in that month) -----
        var topIds = attemptsThisMonth.GroupBy(a => a.UserId)
            .Select(g => new { UserId = g.Key, Xp = g.Sum(a => (long)a.XpEarned), Quizzes = g.Count() })
            .OrderByDescending(x => x.Xp).Take(5).ToList();
        var topUserIds = topIds.Select(x => x.UserId).ToList();
        var topUsers = await _db.Users.Where(u => topUserIds.Contains(u.Id)).ToListAsync();

        var topLearners = topIds.Select(x =>
        {
            var u = topUsers.FirstOrDefault(t => t.Id == x.UserId);
            return new TopLearnerRow { Username = u?.Username ?? "(deleted)", Level = u?.Level ?? 0, Quizzes = x.Quizzes, Xp = x.Xp };
        }).ToList();

        var admins = await _db.Users.Where(u => u.Role == UserRole.Admin)
            .OrderBy(u => u.Username).Select(u => u.Username).Take(2).ToListAsync();

        var vm = new StatsViewModel
        {
            MonthValue = selected.ToString("yyyy-MM", inv),
            MonthLabel = selected.ToString("MMMM yyyy", inv),
            PreviousMonthLabel = prevMonth.ToString("MMMM yyyy", inv),
            MaxMonthValue = thisMonth.ToString("yyyy-MM", inv),
            PrevMonthValue = prevMonth.ToString("yyyy-MM", inv),
            NextMonthValue = selected < thisMonth ? selected.AddMonths(1).ToString("yyyy-MM", inv) : null,
            PeriodStart = selected,
            PeriodEnd = selected.AddMonths(1).AddDays(-1),

            ReportNo = $"STAT-{selected:yyyyMM}-{now:ddHHmm}",
            GeneratedBy = User.Identity?.Name ?? "Administrator",
            GeneratedAt = now,

            Metrics = metrics,
            Monthly = monthly,

            TotalUsersAtEnd = await _db.Users.NotDeleted().CountAsync(u => u.CreatedAt < e0),
            VipMembersNow = await _db.Users.CountAsync(u => u.IsVip),
            OpenTickets = await _db.SupportTickets.CountAsync(t => t.Status == TicketStatus.Open),
            InProgressTickets = await _db.SupportTickets.CountAsync(t => t.Status == TicketStatus.InProgress),
            PendingReports = await _db.Reports.CountAsync(r => r.Status == ReportStatus.Pending),
            BlockedUsers = await _db.Users.NotDeleted().CountAsync(u => u.IsBlocked),

            TopLearners = topLearners,
            Admins = admins,
            EducatorsCount = RoleCount(UserRole.Educator),
            LearnersCount = RoleCount(UserRole.Learner),
            TopCourses = courses.Select(x => new NameCountRow { Name = x.Name, Count = x.Count }).ToList(),
            ChartsJson = JsonSerializer.Serialize(charts, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })
        };
        return vm;
    }
}
