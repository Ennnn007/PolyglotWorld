using PolyglotWorld.Models;

namespace PolyglotWorld.ViewModels;

public class CourseCardViewModel
{
    public Course Course { get; set; } = null!;
    public int LessonCount { get; set; }
    public int PassedCount { get; set; }
    public int Percent => LessonCount == 0 ? 0 : PassedCount * 100 / LessonCount;
}

public class LearnIndexViewModel
{
    public bool IsVip { get; set; }
    public List<Language> Languages { get; set; } = new();
    public int? LanguageId { get; set; }
    public List<int> LearningLanguageIds { get; set; } = new();

    /// <summary>The learner has not chosen a language to learn yet</summary>
    public bool NeedsLanguage { get; set; }
    public List<CourseCardViewModel> Courses { get; set; } = new();
}

public class LessonRowViewModel
{
    public Lesson Lesson { get; set; } = null!;
    public int QuestionCount { get; set; }
    public bool Passed { get; set; }
    public int? BestPercent { get; set; }
}

public class LearnCourseViewModel
{
    public Course Course { get; set; } = null!;
    public List<LessonRowViewModel> Lessons { get; set; } = new();
    public int Percent { get; set; }
}

public class LessonPageViewModel
{
    public Lesson Lesson { get; set; } = null!;
    public int QuestionCount { get; set; }
    public Dictionary<QuestionType, int> TypeCounts { get; set; } = new();
    public int? BestPercent { get; set; }
    public int Hearts { get; set; }
    public bool IsVip { get; set; }
}

public class QuizViewModel
{
    public Lesson Lesson { get; set; } = null!;
    public List<Question> Questions { get; set; } = new();
    public QuestionType? Type { get; set; }
    public string SpeechLang { get; set; } = "en-US";
    public int Hearts { get; set; }
    public bool IsVip { get; set; }
}

public class ReviewItem
{
    public QuestionType Type { get; set; }
    public string Question { get; set; } = string.Empty;
    public string YourAnswer { get; set; } = string.Empty;
    public string CorrectAnswer { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}

public class QuizResultViewModel
{
    public int LessonId { get; set; }
    public string LessonTitle { get; set; } = string.Empty;
    public int CourseId { get; set; }
    public QuestionType? Type { get; set; }

    public int Score { get; set; }
    public int Total { get; set; }
    public bool Passed { get; set; }
    public bool Perfect { get; set; }
    public bool IsRepeat { get; set; }

    public int XpEarned { get; set; }
    public int GemsEarned { get; set; }
    public int StarsEarned { get; set; }
    public int HeartsLost { get; set; }
    public int HeartsLeft { get; set; }
    public bool IsVip { get; set; }

    public int StreakDays { get; set; }
    public bool StreakIncreased { get; set; }
    public int Level { get; set; }
    public bool LeveledUp { get; set; }

    public List<ReviewItem> Review { get; set; } = new();
}

public class SkillRowViewModel
{
    public Lesson Lesson { get; set; } = null!;
    public int MatchingQuestions { get; set; }
    public bool IsLearningLanguage { get; set; }
}
