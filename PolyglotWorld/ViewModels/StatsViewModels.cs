namespace PolyglotWorld.ViewModels;

/// <summary>Monthly statistics report (admin). Everything is for ONE chosen month.</summary>
public class StatsViewModel
{
    // ----- the chosen month -----
    public string MonthValue { get; set; } = "";         // 2026-11  (for the month picker)
    public string MonthLabel { get; set; } = "";         // November 2026
    public string PreviousMonthLabel { get; set; } = ""; // October 2026
    public string MaxMonthValue { get; set; } = "";
    public string PrevMonthValue { get; set; } = "";
    public string? NextMonthValue { get; set; }          // null when this is the current month
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }               // last day of the month

    // ----- report details (shown on the printed report) -----
    public string ReportNo { get; set; } = "";
    public string GeneratedBy { get; set; } = "";
    public DateTime GeneratedAt { get; set; }

    // ----- the key figures: this month compared with the month before -----
    public List<MetricRow> Metrics { get; set; } = new();

    // ----- the last 12 months, one row per month -----
    public List<MonthlyRow> Monthly { get; set; } = new();

    // ----- the situation of the site -----
    public int TotalUsersAtEnd { get; set; }   // registered users at the end of the chosen month
    public int VipMembersNow { get; set; }
    public int OpenTickets { get; set; }
    public int InProgressTickets { get; set; }
    public int PendingReports { get; set; }
    public int BlockedUsers { get; set; }

    public List<TopLearnerRow> TopLearners { get; set; } = new();

    // used by the printed report
    public List<string> Admins { get; set; } = new();
    public int EducatorsCount { get; set; }
    public int LearnersCount { get; set; }
    public List<NameCountRow> TopCourses { get; set; } = new();

    // the charts (all the numbers as one JSON text for the page)
    public string ChartsJson { get; set; } = "{}";
}

public class MetricRow
{
    public string Label { get; set; } = "";
    public string Icon { get; set; } = "";
    public string CurrentText { get; set; } = "";
    public string PreviousText { get; set; } = "";
    public string ChangeText { get; set; } = "";
    /// <summary>up, down or same</summary>
    public string Trend { get; set; } = "same";
}

public class MonthlyRow
{
    public string Label { get; set; } = "";
    public bool IsSelected { get; set; }
    public int NewUsers { get; set; }
    public int ActiveLearners { get; set; }
    public int Quizzes { get; set; }
    public long Xp { get; set; }
    public int Purchases { get; set; }
    public decimal Revenue { get; set; }
}

public class TopLearnerRow
{
    public string Username { get; set; } = "";
    public int Level { get; set; }
    public int Quizzes { get; set; }
    public long Xp { get; set; }
}

public class NameCountRow
{
    public string Name { get; set; } = "";
    public int Count { get; set; }
}
