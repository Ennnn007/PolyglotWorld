using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.Services;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;

    public HomeController(AppDbContext db) => _db = db;

    // Public landing page. Logged-in users go straight to their own dashboard.
    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction(nameof(Dashboard));

        var vm = new LandingViewModel
        {
            LearnerCount = await _db.Users.NotDeleted().CountAsync(u => u.Role == UserRole.Learner),
            LanguageCount = await _db.Languages.CountAsync(l => l.IsActive),
            CourseCount = await _db.Courses.CountAsync(c => c.IsPublished),
            Languages = await _db.Languages.Where(l => l.IsActive).OrderBy(l => l.Name).ToListAsync()
        };
        return View(vm);
    }

    // One URL, three different dashboards depending on the role
    [Authorize]
    public async Task<IActionResult> Dashboard()
    {
        var current = await GetCurrentUserAsync();
        if (current == null)
        {
            // cookie exists but the account is gone (e.g. database was reset)
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Index));
        }

        // a learner who has not chosen a language yet goes through the welcome setup first
        if (current.Role == UserRole.Learner &&
            !await _db.UserLanguages.AnyAsync(x => x.UserId == current.Id && x.IsLearning))
        {
            return RedirectToAction("Index", "Onboarding");
        }

        return current.Role switch
        {
            UserRole.Admin => View("AdminDashboard", await BuildAdminAsync(current)),
            UserRole.Educator => View("EducatorDashboard", await BuildEducatorAsync(current)),
            _ => View("LearnerDashboard", await BuildLearnerAsync(current))
        };
    }

    public IActionResult About() => View();

    public IActionResult Privacy() => View();

    // ---------------- helpers ----------------
    private async Task<Models.User?> GetCurrentUserAsync()
    {
        var idText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idText, out var id)) return null;
        return await _db.Users.FindAsync(id);
    }

    private async Task<AdminDashboardViewModel> BuildAdminAsync(Models.User admin)
    {
        return new AdminDashboardViewModel
        {
            Admin = admin,
            TotalUsers = await _db.Users.NotDeleted().CountAsync(),
            LearnerCount = await _db.Users.NotDeleted().CountAsync(u => u.Role == UserRole.Learner),
            EducatorCount = await _db.Users.NotDeleted().CountAsync(u => u.Role == UserRole.Educator),
            AdminCount = await _db.Users.NotDeleted().CountAsync(u => u.Role == UserRole.Admin),
            BlockedCount = await _db.Users.NotDeleted().CountAsync(u => u.IsBlocked),
            VipCount = await _db.Users.CountAsync(u => u.IsVip),

            LanguageCount = await _db.Languages.CountAsync(),
            CourseCount = await _db.Courses.CountAsync(),
            PublishedCourseCount = await _db.Courses.CountAsync(c => c.IsPublished),
            LessonCount = await _db.Lessons.CountAsync(),
            QuestionCount = await _db.Questions.CountAsync(),
            PostCount = await _db.Posts.CountAsync(),
            ShopItemCount = await _db.ShopItems.CountAsync(),

            RecentUsers = await _db.Users.NotDeleted().OrderByDescending(u => u.CreatedAt).Take(5).ToListAsync(),
            TopLearners = await _db.Users.NotDeleted().Where(u => u.Role == UserRole.Learner)
                                         .OrderByDescending(u => u.Xp).Take(5).ToListAsync()
        };
    }

    private async Task<EducatorDashboardViewModel> BuildEducatorAsync(Models.User educator)
    {
        var myCourses = _db.Courses.Where(c => c.CreatedByUserId == educator.Id);

        return new EducatorDashboardViewModel
        {
            Educator = educator,
            CourseCount = await myCourses.CountAsync(),
            PublishedCount = await myCourses.CountAsync(c => c.IsPublished),
            LessonCount = await _db.Lessons.CountAsync(l => l.Course!.CreatedByUserId == educator.Id),
            QuestionCount = await _db.Questions.CountAsync(q => q.Lesson!.Course!.CreatedByUserId == educator.Id),
            AttemptCount = await _db.QuizAttempts.CountAsync(a => a.Lesson!.Course!.CreatedByUserId == educator.Id),
            RecentCourses = await myCourses.Include(c => c.Language).Include(c => c.Lessons)
                                           .OrderByDescending(c => c.CreatedAt).Take(6).ToListAsync()
        };
    }

    private async Task<LearnerDashboardViewModel> BuildLearnerAsync(Models.User learner)
    {
        return new LearnerDashboardViewModel
        {
            Learner = learner,
            Rank = await _db.Users.NotDeleted().CountAsync(u => u.Role == UserRole.Learner && u.Xp > learner.Xp) + 1,
            LearningLanguages = await _db.UserLanguages.Include(x => x.Language)
                                         .Where(x => x.UserId == learner.Id && x.IsLearning).ToListAsync(),
            AvailableCourses = await _db.Courses.Include(c => c.Language).Include(c => c.Lessons)
                                        .Where(c => c.IsPublished).OrderBy(c => c.Title).Take(6).ToListAsync(),
            TopLearners = await _db.Users.NotDeleted().Where(u => u.Role == UserRole.Learner)
                                         .OrderByDescending(u => u.Xp).Take(5).ToListAsync()
        };
    }
}
