using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using System.Collections.Concurrent;
using System.Security.Claims;

namespace PolyglotWorld.Hubs;

/// <summary>
/// Signalling server for group calls. It never sees audio or video: the browsers send those directly to each
/// other (WebRTC). The hub only introduces people to each other and passes the connection messages along.
/// </summary>
[Authorize]
public class CallHub : Hub
{
    private sealed class Peer
    {
        public string ConnectionId { get; init; } = "";
        public string Code { get; init; } = "";
        public string Name { get; init; } = "";
        public int UserId { get; init; }
        public bool AudioOn { get; set; } = true;
        public bool VideoOn { get; set; }
    }

    private static readonly ConcurrentDictionary<string, Peer> Peers = new();
    private static readonly object JoinLock = new();

    private readonly AppDbContext _db;

    public CallHub(AppDbContext db) => _db = db;

    private int CurrentUserId =>
        int.TryParse(Context.User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    // ---------------- a person enters the room ----------------
    public async Task<object> Join(string code)
    {
        code = (code ?? "").Trim().ToLowerInvariant();

        var room = await _db.CallRooms.AsNoTracking().FirstOrDefaultAsync(r => r.Code == code && r.IsActive);
        if (room == null) return new { ok = false, error = "This meeting has ended or does not exist." };

        var userId = CurrentUserId;
        Peer? me = null;
        List<Peer> others;
        string? error = null;

        lock (JoinLock)
        {
            others = Peers.Values.Where(p => p.Code == code && p.ConnectionId != Context.ConnectionId).ToList();

            if (others.Any(p => p.UserId == userId))
                error = "You are already in this meeting in another window.";
            else if (others.Count >= room.MaxParticipants)
                error = $"This meeting is full ({room.MaxParticipants} people). VIP members and educators can host bigger meetings.";
            else
            {
                me = new Peer
                {
                    ConnectionId = Context.ConnectionId,
                    Code = code,
                    Name = Context.User?.Identity?.Name ?? "Guest",
                    UserId = userId,
                    VideoOn = room.Type == CallKind.Video
                };
                Peers[Context.ConnectionId] = me;
            }
        }

        if (me == null) return new { ok = false, error };

        await Groups.AddToGroupAsync(Context.ConnectionId, code);
        await Clients.OthersInGroup(code).SendAsync("PeerJoined",
            new { connectionId = me.ConnectionId, name = me.Name, audioOn = me.AudioOn, videoOn = me.VideoOn });

        return new
        {
            ok = true,
            me = Context.ConnectionId,
            isHost = room.HostId == userId,
            peers = others.Select(p => new { connectionId = p.ConnectionId, name = p.Name, audioOn = p.AudioOn, videoOn = p.VideoOn })
        };
    }

    // ---------------- pass a WebRTC message (offer / answer / ice candidate) to one person ----------------
    public async Task SendSignal(string targetConnectionId, string type, string data)
    {
        if (data == null || data.Length > 30000) return;
        if (!Peers.TryGetValue(Context.ConnectionId, out var me)) return;
        if (!Peers.TryGetValue(targetConnectionId, out var target) || target.Code != me.Code) return;   // same room only

        await Clients.Client(targetConnectionId).SendAsync("Signal", me.ConnectionId, me.Name, type, data);
    }

    // ---------------- microphone / camera switched on or off ----------------
    public async Task UpdateState(bool audioOn, bool videoOn)
    {
        if (!Peers.TryGetValue(Context.ConnectionId, out var me)) return;
        me.AudioOn = audioOn;
        me.VideoOn = videoOn;
        await Clients.OthersInGroup(me.Code).SendAsync("PeerState", me.ConnectionId, audioOn, videoOn);
    }

    // ---------------- text chat inside the call ----------------
    public async Task SendChat(string text)
    {
        if (!Peers.TryGetValue(Context.ConnectionId, out var me)) return;

        text = (text ?? "").Trim();
        if (text.Length == 0 || text.Length > 500) return;

        await Clients.Group(me.Code).SendAsync("Chat", me.Name, text, DateTime.UtcNow.ToString("o"));
    }

    // ---------------- leaving ----------------
    public async Task Leave() => await RemovePeerAsync();

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await RemovePeerAsync();
        await base.OnDisconnectedAsync(exception);
    }

    private async Task RemovePeerAsync()
    {
        if (Peers.TryRemove(Context.ConnectionId, out var me))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, me.Code);
            await Clients.OthersInGroup(me.Code).SendAsync("PeerLeft", me.ConnectionId);
        }
    }
}
