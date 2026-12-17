using System.ComponentModel.DataAnnotations;

namespace PolyglotWorld.Models;

public enum CourseLevel { Beginner = 0, Intermediate = 1, Advanced = 2 }
public enum QuestionType { MultipleChoice = 0, Listening = 1, Writing = 2, Speaking = 3 }

public class Language
{
    public int Id { get; set; }
    [Required, StringLength(60)] public string Name { get; set; } = string.Empty;
    [StringLength(60)] public string? NativeName { get; set; }
    [Required, StringLength(10)] public string Code { get; set; } = string.Empty;
    [StringLength(10)] public string? FlagEmoji { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Course> Courses { get; set; } = new List<Course>();
}

public class UserLanguage
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int LanguageId { get; set; }
    public Language? Language { get; set; }

    /// <summary>true = the user is learning it, false = the user speaks it</summary>
    public bool IsLearning { get; set; }
    public CourseLevel Level { get; set; } = CourseLevel.Beginner;
}

public class Course
{
    public int Id { get; set; }
    public int LanguageId { get; set; }
    public Language? Language { get; set; }

    [Required, StringLength(120)] public string Title { get; set; } = string.Empty;
    [StringLength(500)] public string? Description { get; set; }
    public CourseLevel Level { get; set; } = CourseLevel.Beginner;
    public bool IsPublished { get; set; }

    /// <summary>Only VIP members can open this course</summary>
    public bool IsVipOnly { get; set; }
    public int? CreatedByUserId { get; set; }
    public User? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
}

public class Lesson
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public Course? Course { get; set; }

    [Required, StringLength(120)] public string Title { get; set; } = string.Empty;
    public string? Content { get; set; }
    public int OrderNo { get; set; }

    public ICollection<Question> Questions { get; set; } = new List<Question>();
}

public class Question
{
    public int Id { get; set; }
    public int LessonId { get; set; }
    public Lesson? Lesson { get; set; }

    public QuestionType Type { get; set; } = QuestionType.MultipleChoice;
    [Required, StringLength(500)] public string Text { get; set; } = string.Empty;
    [StringLength(200)] public string? OptionA { get; set; }
    [StringLength(200)] public string? OptionB { get; set; }
    [StringLength(200)] public string? OptionC { get; set; }
    [StringLength(200)] public string? OptionD { get; set; }
    [StringLength(200)] public string? CorrectAnswer { get; set; }
    public string? MediaPath { get; set; }   // audio file for listening questions
    [StringLength(300)] public string? SpokenText { get; set; }   // sentence the browser reads aloud when there is no audio file
    public int XpReward { get; set; } = 10;
}

public class QuizAttempt
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int LessonId { get; set; }
    public Lesson? Lesson { get; set; }

    public int Score { get; set; }
    public int TotalQuestions { get; set; }
    public int XpEarned { get; set; }
    public DateTime AttemptedAt { get; set; } = DateTime.UtcNow;
}
