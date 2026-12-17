using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.Services;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

/// <summary>First-login setup for learners: languages to learn, languages they speak, level and daily goal.</summary>
[Authorize(Roles = "Learner")]
public class OnboardingController : Controller
{
    private static readonly int[] GoalOptions = { 5, 10, 15, 30, 60 };

    private readonly AppDbContext _db;
    private readonly LanguageAccessService _access;

    public OnboardingController(AppDbContext db, LanguageAccessService access)
    {
        _db = db;
        _access = access;
    }

    private int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await _db.Users.FindAsync(CurrentUserId);
        if (user == null) return NotFound();

        var existing = await _db.UserLanguages.Where(x => x.UserId == user.Id).ToListAsync();
        var learning = existing.Where(x => x.IsLearning).ToList();

        var vm = new OnboardingViewModel
        {
            Languages = await ActiveLanguagesAsync(),
            LearningIds = learning.Select(x => x.LanguageId).Distinct().ToList(),
            SpokenIds = existing.Where(x => !x.IsLearning).Select(x => x.LanguageId).Distinct().ToList(),
            Levels = learning.GroupBy(x => x.LanguageId).ToDictionary(g => g.Key, g => g.First().Level),
            DailyGoalMinutes = GoalOptions.Contains(user.DailyGoalMinutes) ? user.DailyGoalMinutes : 15,
            IsFirstTime = !learning.Any(),
            IsVip = user.IsVip
        };
        await FillLimitsAsync(vm, user);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(OnboardingViewModel vm)
    {
        var user = await _db.Users.FindAsync(CurrentUserId);
        if (user == null) return NotFound();

        var languages = await ActiveLanguagesAsync();
        var activeIds = languages.Select(l => l.Id).ToHashSet();

        // only accept real, active languages
        vm.LearningIds = vm.LearningIds.Distinct().Where(activeIds.Contains).ToList();
        vm.SpokenIds = vm.SpokenIds.Distinct().Where(activeIds.Contains).ToList();

        if (!vm.LearningIds.Any())
            ModelState.AddModelError(string.Empty, "Please choose at least one language you want to learn.");

        // ---- how many languages? free = 1 at a time, VIP = 2. A finished language does not use up a slot. ----
        var statuses = await _access.GetStatusesAsync(user.Id, user.IsVip);
        var completedIds = statuses.Where(x => x.Completed).Select(x => x.LanguageId).ToHashSet();
        var oldLearningIds = statuses.Select(x => x.LanguageId).ToHashSet();
        var lockedIds = statuses.Where(x => x.Started && !x.Completed && activeIds.Contains(x.LanguageId))
            .Select(x => x.LanguageId).ToList();
        var names = languages.ToDictionary(l => l.Id, l => l.Name);

        // a language you started stays until you finish all its lessons
        var dropped = lockedIds.Where(id => !vm.LearningIds.Contains(id)).ToList();
        if (dropped.Any())
            ModelState.AddModelError(string.Empty,
                $"You are still learning {string.Join(", ", dropped.Select(id => names[id]))}. Finish all its lessons before you stop learning it.");

        var slots = LanguageAccessService.Slots(user.IsVip);
        var activeChosen = vm.LearningIds.Where(id => !completedIds.Contains(id)).ToList();
        if (activeChosen.Count > slots && activeChosen.Except(oldLearningIds).Any())
            ModelState.AddModelError(string.Empty, user.IsVip
                ? "VIP members can learn up to 2 languages at the same time. Finish one of them to start another."
                : "A free account learns 1 language at a time. Finish all the lessons of your current language to start the next one, or get VIP to learn 2 at the same time.");
        if (!vm.SpokenIds.Any())
            ModelState.AddModelError(string.Empty, "Please choose at least one language you speak.");
        if (vm.LearningIds.Intersect(vm.SpokenIds).Any())
            ModelState.AddModelError(string.Empty, "A language cannot be both a language you speak and a language you want to learn.");
        if (!GoalOptions.Contains(vm.DailyGoalMinutes))
            ModelState.AddModelError(string.Empty, "Please choose a daily goal.");

        if (!ModelState.IsValid)
        {
            vm.Languages = languages;
            await FillLimitsAsync(vm, user);
            vm.IsFirstTime = !await _db.UserLanguages.AnyAsync(x => x.UserId == user.Id && x.IsLearning);
            return View(vm);
        }

        // replace the old choices with the new ones
        var old = await _db.UserLanguages.Where(x => x.UserId == user.Id).ToListAsync();
        _db.UserLanguages.RemoveRange(old);

        foreach (var id in vm.LearningIds)
        {
            _db.UserLanguages.Add(new UserLanguage
            {
                UserId = user.Id,
                LanguageId = id,
                IsLearning = true,
                Level = vm.Levels.TryGetValue(id, out var level) ? level : CourseLevel.Beginner
            });
        }
        foreach (var id in vm.SpokenIds)
        {
            _db.UserLanguages.Add(new UserLanguage { UserId = user.Id, LanguageId = id, IsLearning = false });
        }

        user.DailyGoalMinutes = vm.DailyGoalMinutes;
        await _db.SaveChangesAsync();

        TempData["Success"] = "You are all set! Pick a course and start learning.";
        return RedirectToAction("Index", "Learn");
    }

    private async Task FillLimitsAsync(OnboardingViewModel vm, Models.User user)
    {
        var statuses = await _access.GetStatusesAsync(user.Id, user.IsVip);
        vm.CompletedIds = statuses.Where(x => x.Completed).Select(x => x.LanguageId).ToList();
        vm.LockedIds = statuses.Where(x => x.Started && !x.Completed).Select(x => x.LanguageId).ToList();
        vm.MaxActive = LanguageAccessService.Slots(user.IsVip);
        vm.IsVip = user.IsVip;
    }

    private Task<List<Language>> ActiveLanguagesAsync() =>
        _db.Languages.Where(l => l.IsActive).OrderBy(l => l.Name).ToListAsync();
}
