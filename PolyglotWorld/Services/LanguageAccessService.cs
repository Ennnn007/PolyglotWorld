using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;

namespace PolyglotWorld.Services;

/// <summary>One language the learner is learning, and how far they are with it.</summary>
/// <param name="Completed">every lesson they are allowed to open was passed</param>
/// <param name="Started">at least one quiz was taken in this language</param>
public record LearningStatus(int LanguageId, bool Completed, bool Started);

/// <summary>
/// Rules for how many languages a learner can learn:
/// a free account learns 1 language at a time, a VIP member learns 2.
/// A finished language does not use up a slot, so the learner can start the next one.
/// </summary>
public class LanguageAccessService
{
    public const int FreeSlots = 1;
    public const int VipSlots = 2;
    private const int PassPercent = 60;   // same pass mark as the quizzes

    private readonly AppDbContext _db;

    public LanguageAccessService(AppDbContext db) => _db = db;

    public static int Slots(bool isVip) => isVip ? VipSlots : FreeSlots;

    public async Task<List<LearningStatus>> GetStatusesAsync(int userId, bool isVip)
    {
        var learningIds = await _db.UserLanguages
            .Where(x => x.UserId == userId && x.IsLearning)
            .Select(x => x.LanguageId).Distinct().ToListAsync();
        if (learningIds.Count == 0) return new List<LearningStatus>();

        var attempts = await _db.QuizAttempts
            .Where(a => a.UserId == userId)
            .Select(a => new { a.LessonId, a.Score, a.TotalQuestions, LanguageId = a.Lesson!.Course!.LanguageId })
            .ToListAsync();

        // lessons this learner can really open in the languages they learn
        var lessons = await _db.Lessons
            .Where(l => learningIds.Contains(l.Course!.LanguageId)
                        && l.Course.IsPublished
                        && l.Course.Language!.IsActive
                        && (isVip || !l.Course.IsVipOnly)
                        && l.Questions.Any())
            .Select(l => new { l.Id, LanguageId = l.Course!.LanguageId, QuestionCount = l.Questions.Count })
            .ToListAsync();

        var result = new List<LearningStatus>();
        foreach (var id in learningIds)
        {
            var mine = lessons.Where(l => l.LanguageId == id).ToList();
            var completed = mine.Count > 0 && mine.All(l => attempts.Any(a =>
                a.LessonId == l.Id
                && a.TotalQuestions == l.QuestionCount
                && a.Score * 100 >= PassPercent * a.TotalQuestions));
            var started = attempts.Any(a => a.LanguageId == id);
            result.Add(new LearningStatus(id, completed, started));
        }
        return result;
    }
}
