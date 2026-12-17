using PolyglotWorld.Models;

namespace PolyglotWorld.ViewModels;

public class RankingRowViewModel
{
    public int Rank { get; set; }
    public User User { get; set; } = null!;
    public int Xp { get; set; }
}

public class RankingViewModel
{
    /// <summary>week, month or all</summary>
    public string Period { get; set; } = "week";
    public string PeriodLabel { get; set; } = "";
    public int? LanguageId { get; set; }
    public string? LanguageName { get; set; }

    public List<Language> Languages { get; set; } = new();
    public List<RankingRowViewModel> Rows { get; set; } = new();

    /// <summary>The logged-in learner's own place (null when not a learner or no XP in this ranking)</summary>
    public RankingRowViewModel? Me { get; set; }
    public bool IsLearner { get; set; }
    public int CurrentUserId { get; set; }
    public int Participants { get; set; }
}
