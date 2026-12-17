using PolyglotWorld.Models;

namespace PolyglotWorld.ViewModels;

public class CallsIndexViewModel
{
    public List<CallRoom> MyRooms { get; set; } = new();
    public List<CallRoom> FriendRooms { get; set; } = new();
    public int NormalLimit { get; set; }
    public int BigLimit { get; set; }
    public bool HasBigRooms { get; set; }
}

public class CallRoomViewModel
{
    public CallRoom Room { get; set; } = null!;
    public string MyName { get; set; } = "";
    public bool IsHost { get; set; }
    public string InviteUrl { get; set; } = "";

    /// <summary>True when the link points to localhost, so nobody else can open it</summary>
    public bool InviteIsLocal { get; set; }
    public List<User> Friends { get; set; } = new();
}
