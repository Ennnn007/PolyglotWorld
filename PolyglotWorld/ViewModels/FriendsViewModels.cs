using PolyglotWorld.Models;

namespace PolyglotWorld.ViewModels;

public class FriendRowViewModel
{
    public int FriendshipId { get; set; }
    public User User { get; set; } = null!;
    public List<UserLanguage> Languages { get; set; } = new();
    public DateTime Since { get; set; }
}

public class BlockedRowViewModel
{
    public User User { get; set; } = null!;
    public DateTime Since { get; set; }
}

public class PartnerSuggestionViewModel
{
    public User User { get; set; } = null!;
    public List<UserLanguage> Languages { get; set; } = new();

    /// <summary>Languages the partner speaks that I am learning (they can help me)</summary>
    public List<Language> CanHelpMeWith { get; set; } = new();

    /// <summary>Languages the partner is learning that I speak (I can help them)</summary>
    public List<Language> IcanHelpWith { get; set; } = new();

    /// <summary>For search results: none, friend, sent (I asked them) or received (they asked me)</summary>
    public string Relation { get; set; } = "none";
    public int FriendshipId { get; set; }

    public bool IsExchange => CanHelpMeWith.Any() && IcanHelpWith.Any();
    public int Score => CanHelpMeWith.Count + IcanHelpWith.Count + (IsExchange ? 10 : 0);
}

public class FriendsIndexViewModel
{
    /// <summary>friends, requests, find or blocked</summary>
    public string Tab { get; set; } = "friends";

    public List<FriendRowViewModel> Friends { get; set; } = new();
    public List<FriendRowViewModel> Incoming { get; set; } = new();
    public List<FriendRowViewModel> Outgoing { get; set; } = new();
    public List<BlockedRowViewModel> Blocked { get; set; } = new();
    public List<PartnerSuggestionViewModel> Suggestions { get; set; } = new();

    public bool HasLanguages { get; set; }
    public bool IsVip { get; set; }

    /// <summary>My own random ID, shown so I can give it to friends</summary>
    public string? MyPublicId { get; set; }

    /// <summary>What the user typed in the search bar (an ID or a name)</summary>
    public string? Query { get; set; }
    public List<PartnerSuggestionViewModel> SearchResults { get; set; } = new();

    /// <summary>True when the search text is my own ID or my own name (I cannot add myself)</summary>
    public bool SearchedSelf { get; set; }
}
