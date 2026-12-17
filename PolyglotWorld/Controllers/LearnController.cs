using System.Security.Claims;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

[Authorize(Roles = "Learner")]
public class LearnController : Controller
{
    private const int MaxHearts = 5;
    private const int PassPercent = 60;

    private static readonly Dictionary<string, string> SpeechCodes = new()
    {
        ["en"] = "en-US",
        ["zh"] = "zh-CN",
        ["ms"] = "ms-MY",
        ["ja"] = "ja-JP",
        ["ko"] = "ko-KR",
        ["es"] = "es-ES",
        ["fr"] = "fr-FR"
    };

    private readonly AppDbContext _db;

    public LearnController(AppDbContext db) => _db = db;

    private int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    // ---------------- Browse courses ----------------
    public async Task<IActionResult> Index(int? languageId)
    {
        var userId = CurrentUserId;

        // a learner only sees the language(s) they are learning
        var learningIds = await MyLearningIdsAsync(userId);
        if (languageId.HasValue && !learningIds.Contains(languageId.Value)) languageId = null;

        var query = _db.Courses
            .Include(c => c.Language)
            .Include(c => c.Lessons).ThenInclude(l => l.Questions)
            .Where(c => c.IsPublished && c.Language!.IsActive && learningIds.Contains(c.LanguageId));

        if (languageId.HasValue) query = query.Where(c => c.LanguageId == languageId.Value);

        var courses = await query.OrderBy(c => c.Language!.Name).ThenBy(c => c.Level).ThenBy(c => c.Title).ToListAsync();
        var attempts = await _db.QuizAttempts.Where(a => a.UserId == userId).ToListAsync();

        var vm = new LearnIndexViewModel
        {
            IsVip = (await LoadUserAsync())?.IsVip == true,
            LanguageId = languageId,
            Languages = await _db.Languages
                .Where(l => l.IsActive && l.Courses.Any(c => c.IsPublished) && learningIds.Contains(l.Id))
                .OrderBy(l => l.Name).ToListAsync(),
            LearningLanguageIds = learningIds,
            NeedsLanguage = learningIds.Count == 0
        };

        foreach (var c in courses)
        {
            var lessons = c.Lessons.Where(l => l.Questions.Any()).ToList();
            vm.Courses.Add(new CourseCardViewModel
            {
                Course = c,
                LessonCount = lessons.Count,
                PassedCount = lessons.Count(l => IsPassed(l, attempts))
            });
        }
        return View(vm);
    }

    // ---------------- One course = list of lessons ----------------
    public async Task<IActionResult> Course(int id)
    {
        var course = await _db.Courses
            .Include(c => c.Language)
            .Include(c => c.Lessons).ThenInclude(l => l.Questions)
            .FirstOrDefaultAsync(c => c.Id == id && c.IsPublished);
        if (course == null) return NotFound();

        var viewer = await LoadUserAsync();
        if (viewer == null) return Forbid();
        if (course.IsVipOnly && !viewer.IsVip) return VipRequired(course.Title);
        if (!await IsMyLanguageAsync(course.LanguageId)) return LanguageLocked(course.Language!.Name);

        var userId = CurrentUserId;
        var attempts = await _db.QuizAttempts
            .Where(a => a.UserId == userId && a.Lesson!.CourseId == id).ToListAsync();

        var lessons = course.Lessons.Where(l => l.Questions.Any()).OrderBy(l => l.OrderNo).ToList();
        var vm = new LearnCourseViewModel
        {
            Course = course,
            Lessons = lessons.Select(l => new LessonRowViewModel
            {
                Lesson = l,
                QuestionCount = l.Questions.Count,
                Passed = IsPassed(l, attempts),
                BestPercent = BestPercent(l, attempts)
            }).ToList()
        };
        vm.Percent = vm.Lessons.Count == 0 ? 0 : vm.Lessons.Count(r => r.Passed) * 100 / vm.Lessons.Count;
        return View(vm);
    }

    // ---------------- Lesson page (content + start quiz) ----------------
    public async Task<IActionResult> Lesson(int id)
    {
        var lesson = await LoadPublishedLessonAsync(id);
        if (lesson == null || !lesson.Questions.Any()) return NotFound();

        var user = await LoadUserAsync();
        if (user == null) return Forbid();
        if (lesson.Course!.IsVipOnly && !user.IsVip) return VipRequired(lesson.Course.Title);
        if (!await IsMyLanguageAsync(lesson.Course.LanguageId)) return LanguageLocked(lesson.Course.Language!.Name);

        var userId = user.Id;
        var attempts = await _db.QuizAttempts.Where(a => a.UserId == userId && a.LessonId == id).ToListAsync();

        return View(new LessonPageViewModel
        {
            Lesson = lesson,
            QuestionCount = lesson.Questions.Count,
            TypeCounts = lesson.Questions.GroupBy(q => q.Type).ToDictionary(g => g.Key, g => g.Count()),
            BestPercent = BestPercent(lesson, attempts),
            Hearts = user.Hearts,
            IsVip = user.IsVip
        });
    }

    // ---------------- Practice by skill (Listening / Speaking / Writing) ----------------
    public async Task<IActionResult> Skill(QuestionType? type)
    {
        if (type == null) return NotFound();

        var userId = CurrentUserId;
        var isVip = (await LoadUserAsync())?.IsVip == true;
        var learningIds = await _db.UserLanguages
            .Where(x => x.UserId == userId && x.IsLearning).Select(x => x.LanguageId).ToListAsync();

        var lessons = await _db.Lessons
            .Include(l => l.Course).ThenInclude(c => c!.Language)
            .Include(l => l.Questions)
            .Where(l => l.Course!.IsPublished && l.Course.Language!.IsActive && (isVip || !l.Course.IsVipOnly) && learningIds.Contains(l.Course.LanguageId) && l.Questions.Any(q => q.Type == type))
            .ToListAsync();

        ViewData["SkillType"] = type.Value;
        var rows = lessons
            .Select(l => new SkillRowViewModel
            {
                Lesson = l,
                MatchingQuestions = l.Questions.Count(q => q.Type == type),
                IsLearningLanguage = learningIds.Contains(l.Course!.LanguageId)
            })
            .OrderByDescending(r => r.IsLearningLanguage)
            .ThenBy(r => r.Lesson.Course!.Title).ThenBy(r => r.Lesson.OrderNo)
            .ToList();

        return View(rows);
    }

    // ---------------- Take the quiz ----------------
    [HttpGet]
    public async Task<IActionResult> Quiz(int lessonId, QuestionType? type)
    {
        var user = await LoadUserAsync();
        if (user == null) return Forbid();

        var lesson = await LoadPublishedLessonAsync(lessonId);
        if (lesson == null) return NotFound();
        if (lesson.Course!.IsVipOnly && !user.IsVip) return VipRequired(lesson.Course.Title);
        if (!await IsMyLanguageAsync(lesson.Course.LanguageId)) return LanguageLocked(lesson.Course.Language!.Name);

        var questions = QuestionsFor(lesson, type);
        if (!questions.Any()) return NotFound();

        if (!user.IsVip && user.Hearts <= 0)
        {
            TempData["Error"] = NoHeartsMessage;
            return RedirectToAction(nameof(Lesson), new { id = lessonId });
        }

        var code = lesson.Course!.Language!.Code;
        return View(new QuizViewModel
        {
            Lesson = lesson,
            Questions = questions,
            Type = type,
            SpeechLang = SpeechCodes.TryGetValue(code, out var speech) ? speech : code,
            Hearts = user.Hearts,
            IsVip = user.IsVip
        });
    }

    // ---------------- Grade the quiz (done on the server, answers are never sent to the browser) ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(int lessonId, QuestionType? type, Dictionary<int, string?>? answers)
    {
        answers ??= new Dictionary<int, string?>();

        var user = await LoadUserAsync();
        if (user == null) return Forbid();

        var lesson = await LoadPublishedLessonAsync(lessonId);
        if (lesson == null) return NotFound();
        if (lesson.Course!.IsVipOnly && !user.IsVip) return VipRequired(lesson.Course.Title);
        if (!await IsMyLanguageAsync(lesson.Course.LanguageId)) return LanguageLocked(lesson.Course.Language!.Name);

        var questions = QuestionsFor(lesson, type);
        if (!questions.Any()) return NotFound();

        if (!user.IsVip && user.Hearts <= 0)
        {
            TempData["Error"] = NoHeartsMessage;
            return RedirectToAction(nameof(Lesson), new { id = lessonId });
        }

        // ----- grading -----
        var review = new List<ReviewItem>();
        int correct = 0, xp = 0;

        foreach (var q in questions)
        {
            answers.TryGetValue(q.Id, out var given);
            given = given?.Trim();

            bool ok;
            string shown;

            if (q.Type == QuestionType.MultipleChoice || q.Type == QuestionType.Listening)
            {
                var chosen = given switch { "A" => q.OptionA, "B" => q.OptionB, "C" => q.OptionC, "D" => q.OptionD, _ => null };
                ok = chosen != null && chosen == q.CorrectAnswer;
                shown = chosen ?? "(no answer)";
            }
            else
            {
                ok = IsAnswerAccepted(q, given);
                shown = string.IsNullOrWhiteSpace(given) ? "(no answer)" : given;
            }

            if (ok) { correct++; xp += q.XpReward; }

            review.Add(new ReviewItem
            {
                Type = q.Type,
                Question = q.Text,
                YourAnswer = shown,
                CorrectAnswer = (q.CorrectAnswer ?? "").Replace("|", " / "),
                IsCorrect = ok
            });
        }

        var total = questions.Count;
        var wrong = total - correct;
        var perfect = correct == total;
        var passed = correct * 100 >= PassPercent * total;

        // doing the same quiz again still gives rewards, but fewer (stops XP farming)
        var userId = user.Id;
        var repeat = await _db.QuizAttempts.AnyAsync(a => a.UserId == userId && a.LessonId == lessonId && a.TotalQuestions == total);
        if (repeat) xp /= 2;

        // an XP Booster from the shop doubles the XP of this quiz (and is used up)
        var notes = new List<string>();
        var booster = await _db.UserItems.Include(x => x.ShopItem)
            .FirstOrDefaultAsync(x => x.UserId == user.Id && x.ShopItem!.ItemType == ShopItemType.XpBooster && x.Quantity > 0);
        if (booster != null && xp > 0)
        {
            xp *= 2;
            booster.Quantity--;
            if (booster.Quantity <= 0) _db.UserItems.Remove(booster);
            notes.Add("⚡ XP Booster used: your XP was doubled!");
        }

        var gems = correct + (perfect && !repeat ? 10 : 0);
        if (user.IsVip) gems = gems * 3 / 2;   // VIP earns 50% more gems
        var stars = perfect && !repeat ? 1 : 0;

        // ----- hearts -----
        var heartsLost = user.IsVip ? 0 : Math.Min(user.Hearts, wrong);
        user.Hearts -= heartsLost;

        // ----- streak -----
        var today = DateTime.Now.Date;
        var last = user.LastStudyDate?.Date;
        var streakIncreased = last != today;
        if (last == today) { /* already studied today */ }
        else if (last == today.AddDays(-1)) user.StreakDays++;
        else if (last != null && user.StreakDays > 0)
        {
            // one or more days were missed: Streak Freezes from the shop can protect the streak
            var missedDays = (today - last.Value).Days - 1;
            var freeze = await _db.UserItems.Include(x => x.ShopItem)
                .FirstOrDefaultAsync(x => x.UserId == user.Id && x.ShopItem!.ItemType == ShopItemType.StreakFreeze && x.Quantity > 0);

            if (freeze != null && freeze.Quantity >= missedDays)
            {
                freeze.Quantity -= missedDays;
                if (freeze.Quantity <= 0) _db.UserItems.Remove(freeze);
                user.StreakDays++;
                notes.Add($"❄️ {missedDays} Streak Freeze(s) protected your streak!");
            }
            else
            {
                user.StreakDays = 1;
            }
        }
        else user.StreakDays = 1;
        user.LastStudyDate = DateTime.Now;

        // ----- xp / level / gems / stars -----
        var levelBefore = user.Level;
        user.Xp += xp;
        user.Gems += gems;
        user.Stars += stars;

        _db.QuizAttempts.Add(new QuizAttempt
        {
            UserId = user.Id,
            LessonId = lessonId,
            Score = correct,
            TotalQuestions = total,
            XpEarned = xp
        });
        await _db.SaveChangesAsync();

        var result = new QuizResultViewModel
        {
            LessonId = lessonId,
            LessonTitle = lesson.Title,
            CourseId = lesson.CourseId,
            Type = type,
            Score = correct,
            Total = total,
            Passed = passed,
            Perfect = perfect,
            IsRepeat = repeat,
            XpEarned = xp,
            GemsEarned = gems,
            StarsEarned = stars,
            HeartsLost = heartsLost,
            HeartsLeft = user.Hearts,
            IsVip = user.IsVip,
            StreakDays = user.StreakDays,
            StreakIncreased = streakIncreased,
            Level = user.Level,
            LeveledUp = user.Level > levelBefore,
            Review = review
        };

        // post -> redirect -> get, so refreshing the result page cannot give XP twice
        TempData["QuizResult"] = JsonSerializer.Serialize(result);
        if (notes.Any()) TempData["Success"] = string.Join(" ", notes);
        return RedirectToAction(nameof(Result));
    }

    [HttpGet]
    public IActionResult Result()
    {
        if (TempData.Peek("QuizResult") is not string json)
            return RedirectToAction(nameof(Index));

        var result = JsonSerializer.Deserialize<QuizResultViewModel>(json);
        if (result == null) return RedirectToAction(nameof(Index));
        return View(result);
    }

    // ---------------- helpers ----------------
    // ---- a learner can only open the language(s) they are learning ----
    private Task<List<int>> MyLearningIdsAsync(int userId) =>
        _db.UserLanguages.Where(x => x.UserId == userId && x.IsLearning)
            .Select(x => x.LanguageId).Distinct().ToListAsync();

    private async Task<bool> IsMyLanguageAsync(int languageId)
    {
        var me = CurrentUserId;
        return await _db.UserLanguages.AnyAsync(x => x.UserId == me && x.IsLearning && x.LanguageId == languageId);
    }

    private IActionResult LanguageLocked(string languageName)
    {
        TempData["Error"] = $"{languageName} is not one of the languages you are learning. Open My languages to choose what you learn.";
        return RedirectToAction("Index", "Onboarding");
    }

    private IActionResult VipRequired(string courseTitle)
    {
        TempData["Error"] = $"\"{courseTitle}\" is for VIP members only. Get VIP to unlock it.";
        return RedirectToAction("Index", "Vip");
    }

    private const string NoHeartsMessage =
        "You are out of hearts ❤️. Hearts refill every new day. (You will also be able to buy extra hearts in the shop soon.)";

    private async Task<Models.User?> LoadUserAsync()
    {
        var user = await _db.Users.FindAsync(CurrentUserId);
        if (user == null) return null;

        // hearts refill on a new day
        if (!user.IsVip && user.Hearts < MaxHearts && user.LastStudyDate.HasValue
            && user.LastStudyDate.Value.Date < DateTime.Now.Date)
        {
            user.Hearts = MaxHearts;
            await _db.SaveChangesAsync();
        }
        return user;
    }

    private Task<Lesson?> LoadPublishedLessonAsync(int id) =>
        _db.Lessons
            .Include(l => l.Course).ThenInclude(c => c!.Language)
            .Include(l => l.Questions)
            .FirstOrDefaultAsync(l => l.Id == id && l.Course!.IsPublished);

    private static List<Question> QuestionsFor(Lesson lesson, QuestionType? type) =>
        lesson.Questions.Where(q => type == null || q.Type == type).OrderBy(q => q.Id).ToList();

    // a lesson counts as passed when the whole lesson quiz was taken with at least 60%
    private static bool IsPassed(Lesson lesson, IEnumerable<QuizAttempt> attempts) =>
        lesson.Questions.Count > 0 &&
        attempts.Any(a => a.LessonId == lesson.Id
                          && a.TotalQuestions == lesson.Questions.Count
                          && a.Score * 100 >= PassPercent * a.TotalQuestions);

    private static int? BestPercent(Lesson lesson, IEnumerable<QuizAttempt> attempts)
    {
        var full = attempts.Where(a => a.LessonId == lesson.Id && a.TotalQuestions == lesson.Questions.Count && a.TotalQuestions > 0).ToList();
        return full.Any() ? full.Max(a => a.Score * 100 / a.TotalQuestions) : null;
    }

    // Writing / Speaking: the educator can list several accepted answers separated by |
    private static bool IsAnswerAccepted(Question q, string? given)
    {
        if (string.IsNullOrWhiteSpace(given)) return false;
        var typed = Normalize(given);
        if (typed.Length == 0) return false;

        var accepted = (q.CorrectAnswer ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var option in accepted)
        {
            var expected = Normalize(option);
            if (expected.Length == 0) continue;
            if (typed == expected) return true;

            // speech recognition often gets one letter wrong, so speaking answers may differ a little
            if (q.Type == QuestionType.Speaking && EditDistance(typed, expected) <= AllowedMistakes(expected.Length)) return true;
        }
        return false;
    }

    private static int AllowedMistakes(int length) => length >= 20 ? 2 : length >= 10 ? 1 : 0;

    private static int EditDistance(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (var i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (var j = 0; j <= b.Length; j++) d[0, j] = j;
        for (var i = 1; i <= a.Length; i++)
            for (var j = 1; j <= b.Length; j++)
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
        return d[a.Length, b.Length];
    }

    // ignore capital letters, punctuation, spaces and accents on Latin letters (é = e) when checking written answers
    private static string Normalize(string? text)
    {
        var decomposed = (text ?? "").Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        var previous = ' ';
        foreach (var ch in decomposed)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark && previous < '\u0250') continue;   // accent on a Latin letter
            if (char.IsLetterOrDigit(ch) || category == UnicodeCategory.NonSpacingMark || category == UnicodeCategory.SpacingCombiningMark)
                sb.Append(ch);
            previous = ch;
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
