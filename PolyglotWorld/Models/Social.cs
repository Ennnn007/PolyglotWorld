namespace PolyglotWorld.Models;

public enum FriendStatus { Pending = 0, Accepted = 1, Declined = 2 }

public class Friendship
{
    public int Id { get; set; }
    public int RequesterId { get; set; }
    public User? Requester { get; set; }
    public int ReceiverId { get; set; }
    public User? Receiver { get; set; }

    public FriendStatus Status { get; set; } = FriendStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>One learner blocked another. A blocked person cannot add, find or message the blocker.</summary>
public class UserBlock
{
    public int Id { get; set; }

    public int BlockerId { get; set; }
    public User? Blocker { get; set; }

    public int BlockedId { get; set; }
    public User? Blocked { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
