using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using PolyglotWorld.Models;

namespace PolyglotWorld.ViewModels;

public class OnboardingViewModel
{
    /// <summary>Languages the learner wants to learn</summary>
    public List<int> LearningIds { get; set; } = new();

    /// <summary>Languages the learner already speaks</summary>
    public List<int> SpokenIds { get; set; } = new();

    /// <summary>Level for each language being learned (key = language id)</summary>
    public Dictionary<int, CourseLevel> Levels { get; set; } = new();

    public int DailyGoalMinutes { get; set; } = 15;

    public bool IsFirstTime { get; set; }

    /// <summary>Free accounts learn 1 language at a time; VIP members learn 2 (set by the server)</summary>
    public bool IsVip { get; set; }

    /// <summary>Languages the learner has finished (they do not use up a learning slot)</summary>
    [ValidateNever]
    public List<int> CompletedIds { get; set; } = new();

    /// <summary>Languages the learner started but has not finished: they cannot stop learning them yet</summary>
    [ValidateNever]
    public List<int> LockedIds { get; set; } = new();

    /// <summary>How many unfinished languages can be learned at the same time (free 1, VIP 2)</summary>
    public int MaxActive { get; set; } = 1;

    [ValidateNever]
    public List<Language> Languages { get; set; } = new();
}
