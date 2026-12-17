using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.Services;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

public class QuestionsController : ContentControllerBase
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public QuestionsController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    [HttpGet]
    public async Task<IActionResult> Create(int lessonId, QuestionType? type)
    {
        var lesson = await _db.Lessons.Include(l => l.Course).FirstOrDefaultAsync(l => l.Id == lessonId);
        if (lesson == null) return NotFound();
        if (!CanManage(lesson.Course!)) return Forbid();

        return View(new QuestionFormViewModel
        {
            LessonId = lesson.Id,
            CourseId = lesson.CourseId,
            LessonTitle = lesson.Title,
            Type = type ?? QuestionType.MultipleChoice
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(QuestionFormViewModel vm)
    {
        var lesson = await _db.Lessons.Include(l => l.Course).FirstOrDefaultAsync(l => l.Id == vm.LessonId);
        if (lesson == null) return NotFound();
        if (!CanManage(lesson.Course!)) return Forbid();

        if (!ModelState.IsValid)
        {
            vm.CourseId = lesson.CourseId;
            vm.LessonTitle = lesson.Title;
            return View(vm);
        }

        var question = new Question { LessonId = lesson.Id };
        await ApplyAsync(question, vm);

        _db.Questions.Add(question);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Question added.";
        return RedirectToAction("Details", "Lessons", new { id = lesson.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var question = await _db.Questions.Include(q => q.Lesson).ThenInclude(l => l!.Course).FirstOrDefaultAsync(q => q.Id == id);
        if (question == null) return NotFound();
        if (!CanManage(question.Lesson!.Course!)) return Forbid();

        var vm = new QuestionFormViewModel
        {
            Id = question.Id,
            LessonId = question.LessonId,
            CourseId = question.Lesson.CourseId,
            LessonTitle = question.Lesson.Title,
            Type = question.Type,
            Text = question.Text,
            OptionA = question.OptionA,
            OptionB = question.OptionB,
            OptionC = question.OptionC,
            OptionD = question.OptionD,
            XpReward = question.XpReward,
            ExistingMediaPath = question.MediaPath,
            SpokenText = question.SpokenText
        };

        if (vm.HasOptions)
        {
            // the correct answer is stored as text, so find which option matches it
            vm.CorrectOption =
                question.CorrectAnswer == question.OptionA ? "A" :
                question.CorrectAnswer == question.OptionB ? "B" :
                question.CorrectAnswer == question.OptionC ? "C" :
                question.CorrectAnswer == question.OptionD ? "D" : null;
        }
        else
        {
            vm.ExpectedAnswer = question.CorrectAnswer;
        }

        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, QuestionFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();

        var question = await _db.Questions.Include(q => q.Lesson).ThenInclude(l => l!.Course).FirstOrDefaultAsync(q => q.Id == id);
        if (question == null) return NotFound();
        if (!CanManage(question.Lesson!.Course!)) return Forbid();

        if (!ModelState.IsValid)
        {
            vm.LessonId = question.LessonId;
            vm.CourseId = question.Lesson.CourseId;
            vm.LessonTitle = question.Lesson.Title;
            vm.ExistingMediaPath = question.MediaPath;
            return View(vm);
        }

        await ApplyAsync(question, vm);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Question updated.";
        return RedirectToAction("Details", "Lessons", new { id = question.LessonId });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var question = await _db.Questions.Include(q => q.Lesson).ThenInclude(l => l!.Course).FirstOrDefaultAsync(q => q.Id == id);
        if (question == null) return NotFound();
        if (!CanManage(question.Lesson!.Course!)) return Forbid();
        return View(question);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var question = await _db.Questions.Include(q => q.Lesson).ThenInclude(l => l!.Course).FirstOrDefaultAsync(q => q.Id == id);
        if (question == null) return NotFound();
        if (!CanManage(question.Lesson!.Course!)) return Forbid();

        var lessonId = question.LessonId;
        var mediaPath = question.MediaPath;

        _db.Questions.Remove(question);
        await _db.SaveChangesAsync();
        AudioStorage.Delete(mediaPath, _env.WebRootPath);

        TempData["Success"] = "Question deleted.";
        return RedirectToAction("Details", "Lessons", new { id = lessonId });
    }

    // Copies the form values onto the question and handles the audio file
    private async Task ApplyAsync(Question question, QuestionFormViewModel vm)
    {
        question.Type = vm.Type;
        question.Text = vm.Text.Trim();
        question.XpReward = vm.XpReward;
        question.SpokenText = vm.Type == QuestionType.Listening ? Clean(vm.SpokenText) : null;

        if (vm.HasOptions)
        {
            question.OptionA = Clean(vm.OptionA);
            question.OptionB = Clean(vm.OptionB);
            question.OptionC = Clean(vm.OptionC);
            question.OptionD = Clean(vm.OptionD);
            question.CorrectAnswer = vm.CorrectOption switch
            {
                "A" => question.OptionA,
                "B" => question.OptionB,
                "C" => question.OptionC,
                _ => question.OptionD
            };
        }
        else
        {
            question.OptionA = question.OptionB = question.OptionC = question.OptionD = null;
            question.CorrectAnswer = Clean(vm.ExpectedAnswer);
        }

        // audio belongs to listening questions only
        if (vm.Type == QuestionType.Listening)
        {
            if (vm.AudioFile != null)
            {
                AudioStorage.Delete(question.MediaPath, _env.WebRootPath);
                question.MediaPath = await AudioStorage.SaveAsync(vm.AudioFile, _env.WebRootPath);
            }
        }
        else if (question.MediaPath != null)
        {
            AudioStorage.Delete(question.MediaPath, _env.WebRootPath);
            question.MediaPath = null;
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
