using PolyglotWorld.Models;

namespace PolyglotWorld.ViewModels;

public class CourseOption
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
}

/// <summary>The main "Learner performance" page of an educator.</summary>
public class PerformanceViewModel
{
    // filters
    public List<CourseOption> Courses { get; set; } = new();
    public int? CourseId { get; set; }
    public string? Search { get; set; }
    public string Sort { get; set; } = "recent";

    // numbers at the top
    public int LearnerCount { get; set; }
    public int AttemptCount { get; set; }
    public int AvgPercent { get; set; }
    public int PassRatePercent { get; set; }
    public int ActiveLearners7Days { get; set; }
    public int NeedAttentionCount { get; set; }

    // used by the printed summary report
    public string ScopeLabel { get; set; } = "";       // "All my courses" or the course title
    public int CourseCount { get; set; }
    public int GradedLessonCount { get; set; }          // lessons that have quiz questions
    public string ReportNo { get; set; } = "";
    public string GeneratedBy { get; set; } = "";
    public string GeneratedByRole { get; set; } = "Educator";
    public DateTime GeneratedAt { get; set; }

    public List<LearnerPerformanceRow> Learners { get; set; } = new();
    public List<LessonPerformanceRow> Lessons { get; set; } = new();

    // all chart numbers as one JSON text for the page
    public string ChartsJson { get; set; } = "{}";
}

public class LearnerPerformanceRow
{
    public int UserId { get; set; }
    public string Username { get; set; } = "";
    public int Level { get; set; }
    public int Attempts { get; set; }
    public int AvgPercent { get; set; }
    public int BestPercent { get; set; }
    public int LessonsPassed { get; set; }
    public int TotalLessons { get; set; }
    public int Xp { get; set; }
    public DateTime LastActive { get; set; }

    /// <summary>Excellent, Good, Inactive or NeedsHelp</summary>
    public string Status { get; set; } = "Good";
}

public class LessonPerformanceRow
{
    public string CourseTitle { get; set; } = "";
    public string Title { get; set; } = "";
    public int Attempts { get; set; }
    public int Learners { get; set; }
    public int? AvgPercent { get; set; }
    public int? PassRatePercent { get; set; }
}

/// <summary>One learner, seen only through the educator's own courses.</summary>
public class LearnerDetailViewModel
{
    public User Learner { get; set; } = null!;
    public List<CourseOption> Courses { get; set; } = new();
    public int? CourseId { get; set; }

    public int Attempts { get; set; }
    public int AvgPercent { get; set; }
    public int BestPercent { get; set; }
    public int XpInCourses { get; set; }
    public DateTime? LastActive { get; set; }
    public string Status { get; set; } = "Good";

    public List<CourseProgressRow> Progress { get; set; } = new();
    public List<AttemptHistoryRow> History { get; set; } = new();
    public string ChartsJson { get; set; } = "{}";
}

public class CourseProgressRow
{
    public string CourseTitle { get; set; } = "";
    public int LessonsPassed { get; set; }
    public int TotalLessons { get; set; }
    public int Attempts { get; set; }
    public int AvgPercent { get; set; }
    public int ProgressPercent => TotalLessons == 0 ? 0 : LessonsPassed * 100 / TotalLessons;
}

public class AttemptHistoryRow
{
    public DateTime At { get; set; }
    public string CourseTitle { get; set; } = "";
    public string LessonTitle { get; set; } = "";
    public int Score { get; set; }
    public int Total { get; set; }
    public int Percent { get; set; }
    public int Xp { get; set; }
    public bool Passed { get; set; }
}

/// <summary>Small helpers so both pages show the status badges the same way.</summary>
public static class PerformanceUi
{
    public static string BadgeClass(string status) => status switch
    {
        "Excellent" => "bg-success",
        "Good" => "bg-primary",
        "Inactive" => "bg-secondary",
        _ => "bg-danger"
    };

    public static string BadgeText(string status) => status switch
    {
        "Excellent" => "Excellent",
        "Good" => "On track",
        "Inactive" => "Inactive 7+ days",
        _ => "Needs help"
    };

    public static string BarClass(int percent) => percent >= 80 ? "bg-success" : percent >= 60 ? "bg-primary" : "bg-danger";
}
