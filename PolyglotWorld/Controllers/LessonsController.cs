using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.Services;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

public class LessonsController : ContentControllerBase
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public LessonsController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    // Lesson page = the lesson info + its list of questions
    public async Task<IActionResult> Details(int id)
    {
        var lesson = await _db.Lessons
            .Include(l => l.Course)
            .Include(l => l.Questions)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (lesson == null) return NotFound();
        if (!CanManage(lesson.Course!)) return Forbid();
        return View(lesson);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int courseId)
    {
        var course = await _db.Courses.Include(c => c.Lessons).FirstOrDefaultAsync(c => c.Id == courseId);
        if (course == null) return NotFound();
        if (!CanManage(course)) return Forbid();

        return View(new LessonFormViewModel
        {
            CourseId = course.Id,
            CourseTitle = course.Title,
            OrderNo = course.Lessons.Any() ? course.Lessons.Max(l => l.OrderNo) + 1 : 1
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LessonFormViewModel vm)
    {
        var course = await _db.Courses.FindAsync(vm.CourseId);
        if (course == null) return NotFound();
        if (!CanManage(course)) return Forbid();

        if (!ModelState.IsValid)
        {
            vm.CourseTitle = course.Title;
            return View(vm);
        }

        _db.Lessons.Add(new Lesson
        {
            CourseId = course.Id,
            Title = vm.Title.Trim(),
            Content = vm.Content?.Trim(),
            OrderNo = vm.OrderNo
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Lesson added.";
        return RedirectToAction("Details", "Courses", new { id = course.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var lesson = await _db.Lessons.Include(l => l.Course).FirstOrDefaultAsync(l => l.Id == id);
        if (lesson == null) return NotFound();
        if (!CanManage(lesson.Course!)) return Forbid();

        return View(new LessonFormViewModel
        {
            Id = lesson.Id,
            CourseId = lesson.CourseId,
            CourseTitle = lesson.Course!.Title,
            Title = lesson.Title,
            Content = lesson.Content,
            OrderNo = lesson.OrderNo
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, LessonFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();

        var lesson = await _db.Lessons.Include(l => l.Course).FirstOrDefaultAsync(l => l.Id == id);
        if (lesson == null) return NotFound();
        if (!CanManage(lesson.Course!)) return Forbid();

        if (!ModelState.IsValid)
        {
            vm.CourseId = lesson.CourseId;
            vm.CourseTitle = lesson.Course!.Title;
            return View(vm);
        }

        lesson.Title = vm.Title.Trim();
        lesson.Content = vm.Content?.Trim();
        lesson.OrderNo = vm.OrderNo;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Lesson updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var lesson = await _db.Lessons.Include(l => l.Course).Include(l => l.Questions).FirstOrDefaultAsync(l => l.Id == id);
        if (lesson == null) return NotFound();
        if (!CanManage(lesson.Course!)) return Forbid();
        return View(lesson);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var lesson = await _db.Lessons.Include(l => l.Course).Include(l => l.Questions).FirstOrDefaultAsync(l => l.Id == id);
        if (lesson == null) return NotFound();
        if (!CanManage(lesson.Course!)) return Forbid();

        var courseId = lesson.CourseId;

        if (await _db.QuizAttempts.AnyAsync(a => a.LessonId == id))
        {
            TempData["Error"] = "Learners have already taken this lesson's quiz, so it cannot be deleted.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var audioFiles = lesson.Questions.Select(q => q.MediaPath).ToList();

        _db.Lessons.Remove(lesson);
        await _db.SaveChangesAsync();

        foreach (var path in audioFiles) AudioStorage.Delete(path, _env.WebRootPath);

        TempData["Success"] = "Lesson deleted.";
        return RedirectToAction("Details", "Courses", new { id = courseId });
    }
}
