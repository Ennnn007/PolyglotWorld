using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

[Authorize]
public class RankingController : Controller
{
    private const int TopCount = 100;

    private readonly AppDbContext _db;

    public RankingController(AppDbContext db) => _db = db;

    private int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public async Task<IActionResult> Index(string? period, int? languageId)
    {
        period = period?.ToLowerInvariant() switch { "month" => "month", "all" => "all", _ => "week" };

        // the start of this week (Monday) / this month, converted to UTC because quiz times are saved in UTC
        var now = DateTime.Now;
        DateTime? start = period switch
        {
            "week" => now.Date.AddDays(-(((int)now.DayOfWeek + 6) % 7)).ToUniversalTime(),
            "month" => new DateTime(now.Year, now.Month, 1).ToUniversalTime(),
            _ => null
        };

        // ----- XP of every learner for this ranking -----
        List<(int UserId, int Xp)> entries;

        if (period == "all" && !languageId.HasValue)
        {
            // overall ranking = total XP
            var users = await _db.Users.Where(u => u.Role == UserRole.Learner && !u.IsBlocked)
                                       .Select(u => new { u.Id, u.Xp }).ToListAsync();
            entries = users.Select(u => (u.Id, u.Xp)).ToList();
        }
        else
        {
            // weekly / monthly / per-language ranking = XP earned from quizzes in that period or language
            var attempts = _db.QuizAttempts.Where(a => a.User!.Role == UserRole.Learner && !a.User.IsBlocked);
            if (start.HasValue) attempts = attempts.Where(a => a.AttemptedAt >= start.Value);
            if (languageId.HasValue) attempts = attempts.Where(a => a.Lesson!.Course!.LanguageId == languageId.Value);

            var grouped = await attempts.GroupBy(a => a.UserId)
                                        .Select(g => new { UserId = g.Key, Xp = g.Sum(a => a.XpEarned) })
                                        .ToListAsync();
            entries = grouped.Where(g => g.Xp > 0).Select(g => (g.UserId, g.Xp)).ToList();
        }

        // ----- positions (learners with the same XP share the same place) -----
        var ranked = new List<(int UserId, int Xp, int Rank)>();
        int position = 0, lastXp = -1, lastRank = 0;
        foreach (var e in entries.OrderByDescending(e => e.Xp).ThenBy(e => e.UserId))
        {
            position++;
            var rank = e.Xp == lastXp ? lastRank : position;
            ranked.Add((e.UserId, e.Xp, rank));
            lastXp = e.Xp;
            lastRank = rank;
        }

        var me = CurrentUserId;
        var top = ranked.Take(TopCount).ToList();
        var myEntry = ranked.FirstOrDefault(r => r.UserId == me);
        var wanted = top.Select(r => r.UserId).ToList();
        if (myEntry != default) wanted.Add(myEntry.UserId);

        var userMap = await _db.Users.Where(u => wanted.Contains(u.Id)).ToDictionaryAsync(u => u.Id);

        var language = languageId.HasValue ? await _db.Languages.FindAsync(languageId.Value) : null;

        var vm = new RankingViewModel
        {
            Period = period,
            PeriodLabel = period switch { "week" => "this week", "month" => "this month", _ => "all time" },
            LanguageId = languageId,
            LanguageName = language?.Name,
            CurrentUserId = me,
            IsLearner = User.IsInRole("Learner"),
            Participants = ranked.Count,
            Languages = await _db.Languages
                .Where(l => l.IsActive && l.Courses.Any(c => c.IsPublished))
                .OrderBy(l => l.Name).ToListAsync(),
            Rows = top.Where(r => userMap.ContainsKey(r.UserId))
                      .Select(r => new RankingRowViewModel { Rank = r.Rank, User = userMap[r.UserId], Xp = r.Xp }).ToList()
        };

        if (myEntry != default && userMap.ContainsKey(myEntry.UserId))
            vm.Me = new RankingRowViewModel { Rank = myEntry.Rank, User = userMap[myEntry.UserId], Xp = myEntry.Xp };

        return View(vm);
    }
}
