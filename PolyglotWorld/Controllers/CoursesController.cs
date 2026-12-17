using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.Services;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

public class CoursesController : ContentControllerBase
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public CoursesController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    public async Task<IActionResult> Index(string? q, int? languageId)
    {
        var query = _db.Courses
            .Include(c => c.Language).Include(c => c.Lessons).Include(c => c.CreatedBy)
            .AsQueryable();

        if (!IsAdmin)
        {
            var me = CurrentUserId;
            query = query.Where(c => c.CreatedByUserId == me);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(c => c.Title.Contains(term));
        }
        if (languageId.HasValue)
            query = query.Where(c => c.LanguageId == languageId.Value);

        var vm = new CourseIndexViewModel
        {
            Search = q,
            LanguageId = languageId,
            Languages = await LanguageOptionsAsync(),
            Courses = await query.OrderBy(c => c.Language!.Name).ThenBy(c => c.Title).ToListAsync()
        };
        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var course = await _db.Courses
            .Include(c => c.Language).Include(c => c.CreatedBy)
            .Include(c => c.Lessons).ThenInclude(l => l.Questions)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (course == null) return NotFound();
        if (!CanManage(course)) return Forbid();
        return View(course);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        return View(new CourseFormViewModel { Languages = await LanguageOptionsAsync() });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CourseFormViewModel vm)
    {
        if (!await _db.Languages.AnyAsync(l => l.Id == vm.LanguageId))
            ModelState.AddModelError(nameof(vm.LanguageId), "Please choose a language.");

        if (!ModelState.IsValid)
        {
            vm.Languages = await LanguageOptionsAsync();
            return View(vm);
        }

        var course = new Course
        {
            LanguageId = vm.LanguageId,
            Title = vm.Title.Trim(),
            Description = vm.Description?.Trim(),
            Level = vm.Level,
            IsVipOnly = vm.IsVipOnly,
            IsPublished = false,
            CreatedByUserId = CurrentUserId
        };
        _db.Courses.Add(course);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Course created. Now add your first lesson.";
        return RedirectToAction(nameof(Details), new { id = course.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var course = await _db.Courses.FindAsync(id);
        if (course == null) return NotFound();
        if (!CanManage(course)) return Forbid();

        return View(new CourseFormViewModel
        {
            Id = course.Id,
            LanguageId = course.LanguageId,
            Title = course.Title,
            Description = course.Description,
            Level = course.Level,
            IsVipOnly = course.IsVipOnly,
            Languages = await LanguageOptionsAsync()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CourseFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();

        var course = await _db.Courses.FindAsync(id);
        if (course == null) return NotFound();
        if (!CanManage(course)) return Forbid();

        if (!await _db.Languages.AnyAsync(l => l.Id == vm.LanguageId))
            ModelState.AddModelError(nameof(vm.LanguageId), "Please choose a language.");

        if (!ModelState.IsValid)
        {
            vm.Languages = await LanguageOptionsAsync();
            return View(vm);
        }

        course.LanguageId = vm.LanguageId;
        course.Title = vm.Title.Trim();
        course.Description = vm.Description?.Trim();
        course.Level = vm.Level;
        course.IsVipOnly = vm.IsVipOnly;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Course updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePublish(int id)
    {
        var course = await _db.Courses
            .Include(c => c.Lessons).ThenInclude(l => l.Questions)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (course == null) return NotFound();
        if (!CanManage(course)) return Forbid();

        if (!course.IsPublished)
        {
            if (!course.Lessons.Any() || course.Lessons.Any(l => !l.Questions.Any()))
            {
                TempData["Error"] = "Before publishing, the course needs at least one lesson and every lesson needs at least one question.";
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        course.IsPublished = !course.IsPublished;
        await _db.SaveChangesAsync();

        TempData["Success"] = course.IsPublished ? "Course published. Learners can see it now." : "Course unpublished and hidden from learners.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var course = await _db.Courses
            .Include(c => c.Language).Include(c => c.Lessons).ThenInclude(l => l.Questions)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (course == null) return NotFound();
        if (!CanManage(course)) return Forbid();
        return View(course);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var course = await _db.Courses
            .Include(c => c.Lessons).ThenInclude(l => l.Questions)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (course == null) return NotFound();
        if (!CanManage(course)) return Forbid();

        if (await _db.QuizAttempts.AnyAsync(a => a.Lesson!.CourseId == id))
        {
            TempData["Error"] = "Learners have already taken quizzes from this course, so it cannot be deleted. Unpublish it instead.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var audioFiles = course.Lessons.SelectMany(l => l.Questions).Select(q => q.MediaPath).ToList();

        _db.Courses.Remove(course);
        await _db.SaveChangesAsync();

        foreach (var path in audioFiles) AudioStorage.Delete(path, _env.WebRootPath);

        TempData["Success"] = $"Course \"{course.Title}\" was deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<List<SelectListItem>> LanguageOptionsAsync()
    {
        var languages = await _db.Languages.OrderBy(l => l.Name).ToListAsync();
        return languages.Select(l => new SelectListItem
        {
            Value = l.Id.ToString(),
            Text = $"{l.FlagEmoji} {l.Name}{(l.IsActive ? "" : " (inactive)")}".Trim()
        }).ToList();
    }
}
