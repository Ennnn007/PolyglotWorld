using PolyglotWorld.Models;

namespace PolyglotWorld.ViewModels;

public class LandingViewModel
{
    public int LearnerCount { get; set; }
    public int LanguageCount { get; set; }
    public int CourseCount { get; set; }
    public List<Language> Languages { get; set; } = new();
}

public class AdminDashboardViewModel
{
    public User Admin { get; set; } = null!;

    public int TotalUsers { get; set; }
    public int LearnerCount { get; set; }
    public int EducatorCount { get; set; }
    public int AdminCount { get; set; }
    public int BlockedCount { get; set; }
    public int VipCount { get; set; }

    public int LanguageCount { get; set; }
    public int CourseCount { get; set; }
    public int PublishedCourseCount { get; set; }
    public int LessonCount { get; set; }
    public int QuestionCount { get; set; }
    public int PostCount { get; set; }
    public int ShopItemCount { get; set; }

    public List<User> RecentUsers { get; set; } = new();
    public List<User> TopLearners { get; set; } = new();
}

public class EducatorDashboardViewModel
{
    public User Educator { get; set; } = null!;

    public int CourseCount { get; set; }
    public int PublishedCount { get; set; }
    public int LessonCount { get; set; }
    public int QuestionCount { get; set; }
    public int AttemptCount { get; set; }

    public List<Course> RecentCourses { get; set; } = new();
}

public class LearnerDashboardViewModel
{
    public User Learner { get; set; } = null!;
    public int Rank { get; set; }

    public List<UserLanguage> LearningLanguages { get; set; } = new();
    public List<Course> AvailableCourses { get; set; } = new();
    public List<User> TopLearners { get; set; } = new();
}
