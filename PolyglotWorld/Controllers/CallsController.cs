using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic;
using PolyglotWorld.Data;
using PolyglotWorld.Hubs;
using PolyglotWorld.Models;
using PolyglotWorld.ViewModels;
using System.Security.Claims;
using System.Security.Cryptography;

namespace PolyglotWorld.Controllers;

/// <summary>Group voice and video calls (like a small Google Meet).</summary>
[Authorize]
public class CallsController : Controller
{
    private const int NormalLimit = 4;   // free learners
    private const int BigLimit = 8;      // VIP learners, educators and admins

    private readonly AppDbContext _db;
    private readonly IHubContext<CallHub> _hub;
    private readonly IConfiguration _config;

    public CallsController(AppDbContext db, IHubContext<CallHub> hub, IConfiguration config)
    {
        _db = db;
        _hub = hub;
        _config = config;
    }

    private int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    // ---------------- lobby ----------------
    public async Task<IActionResult> Index()
    {
        var me = CurrentUserId;
        var user = await _db.Users.FindAsync(me);
        if (user == null) return Forbid();

        var friendIds = await FriendIdsAsync(me);

        return View(new CallsIndexViewModel
        {
            NormalLimit = NormalLimit,
            BigLimit = BigLimit,
            HasBigRooms = HasBigRooms(user),
            MyRooms = await _db.CallRooms.Where(r => r.HostId == me).OrderByDescending(r => r.CreatedAt).Take(8).ToListAsync(),
            FriendRooms = await _db.CallRooms.Include(r => r.Host)
                .Where(r => r.IsActive && friendIds.Contains(r.HostId)).OrderByDescending(r => r.CreatedAt).Take(10).ToListAsync()
        });
    }

    // ---------------- start a meeting ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string? title, CallKind type)
    {
        var room = await CreateRoomAsync(title, type);
        if (room == null) return Forbid();
        return RedirectToAction(nameof(Room), new { code = room.Code });
    }

    // ---------------- join with a code or a pasted link ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Join(string? code)
    {
        code = (code ?? "").Trim();
        var cut = code.IndexOfAny(new[] { '?', '#' });
        if (cut >= 0) code = code.Substring(0, cut);
        code = code.TrimEnd('/').Split('/').Last().ToLowerInvariant();

        var room = string.IsNullOrEmpty(code) ? null : await _db.CallRooms.FirstOrDefaultAsync(r => r.Code == code && r.IsActive);
        if (room == null)
        {
            TempData["Error"] = "We could not find an active meeting with that code.";
            return RedirectToAction(nameof(Index));
        }
        return RedirectToAction(nameof(Room), new { code = room.Code });
    }

    // ---------------- the call page ----------------
    public async Task<IActionResult> Room(string code)
    {
        code = (code ?? "").Trim().ToLowerInvariant();
        var room = await _db.CallRooms.Include(r => r.Host).FirstOrDefaultAsync(r => r.Code == code);
        if (room == null) return NotFound();
        if (!room.IsActive) return View("Ended", room);

        var me = CurrentUserId;
        var inviteUrl = BuildInviteUrl(room.Code);
        var vm = new CallRoomViewModel
        {
            Room = room,
            MyName = User.Identity?.Name ?? "Guest",
            IsHost = room.HostId == me,
            InviteUrl = inviteUrl,
            InviteIsLocal = Uri.TryCreate(inviteUrl, UriKind.Absolute, out var u) && u.IsLoopback
        };

        if (User.IsInRole("Learner"))
        {
            var friendIds = await FriendIdsAsync(me);
            vm.Friends = await _db.Users.Where(u => friendIds.Contains(u.Id) && !u.IsBlocked).OrderBy(u => u.Username).ToListAsync();
        }
        return View(vm);
    }

    // ---------------- the host ends the meeting for everybody ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> End(string code)
    {
        code = (code ?? "").Trim().ToLowerInvariant();
        var room = await _db.CallRooms.FirstOrDefaultAsync(r => r.Code == code);
        if (room == null) return NotFound();
        if (room.HostId != CurrentUserId && !User.IsInRole("Admin")) return Forbid();

        room.IsActive = false;
        room.EndedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await _hub.Clients.Group(room.Code).SendAsync("RoomEnded");

        TempData["Success"] = "The meeting was ended.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- send a friend the link as a chat message ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> InviteFriend(string code, int friendId)
    {
        var me = CurrentUserId;
        var room = await _db.CallRooms.FirstOrDefaultAsync(r => r.Code == code && r.IsActive);
        if (room == null) return NotFound();

        if (!await IsFriendAsync(me, friendId))
        {
            TempData["Error"] = "You can only invite your friends.";
            return RedirectToAction(nameof(Room), new { code });
        }

        await SendInviteMessageAsync(me, friendId, room);
        TempData["Success"] = "Invitation sent in chat.";
        return RedirectToAction(nameof(Room), new { code });
    }

    // ---------------- "Call" button in a chat: new room + invitation + go ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> StartWithFriend(int friendId, CallKind type)
    {
        var me = CurrentUserId;
        if (!await IsFriendAsync(me, friendId))
        {
            TempData["Error"] = "You can only call your friends.";
            return RedirectToAction("Index", "Friends");
        }

        var friend = await _db.Users.FindAsync(friendId);
        var room = await CreateRoomAsync($"{User.Identity?.Name} & {friend?.Username}", type);
        if (room == null) return Forbid();

        await SendInviteMessageAsync(me, friendId, room);
        return RedirectToAction(nameof(Room), new { code = room.Code });
    }

    // ---------------- helpers ----------------

    /// <summary>
    /// The link we give to other people. If "Call:PublicUrl" is set in appsettings.json (for example your Dev Tunnel
    /// or website address) it is used, because "localhost" only works on the computer that runs the site.
    /// </summary>
    private string BuildInviteUrl(string code)
    {
        var path = Url.Action(nameof(Room), "Calls", new { code }) ?? "";
        var publicUrl = (_config["Call:PublicUrl"] ?? "").Trim().TrimEnd('/');
        return string.IsNullOrEmpty(publicUrl)
            ? (Url.Action(nameof(Room), "Calls", new { code }, Request.Scheme) ?? "")
            : publicUrl + path;
    }

    private static bool HasBigRooms(Models.User user) => user.IsVip || user.Role != UserRole.Learner;

    private async Task<CallRoom?> CreateRoomAsync(string? title, CallKind type)
    {
        var me = CurrentUserId;
        var user = await _db.Users.FindAsync(me);
        if (user == null) return null;

        title = string.IsNullOrWhiteSpace(title) ? $"{user.Username}'s {(type == CallKind.Video ? "meeting" : "call")}" : title.Trim();
        if (title.Length > 80) title = title.Substring(0, 80);

        string code;
        do { code = NewCode(); } while (await _db.CallRooms.AnyAsync(r => r.Code == code));

        var room = new CallRoom
        {
            Code = code,
            Title = title,
            Type = type,
            HostId = me,
            MaxParticipants = HasBigRooms(user) ? BigLimit : NormalLimit
        };
        _db.CallRooms.Add(room);
        await _db.SaveChangesAsync();
        return room;
    }

    private async Task SendInviteMessageAsync(int me, int friendId, CallRoom room)
    {
        var link = BuildInviteUrl(room.Code);
        var kind = room.Type == CallKind.Video ? "video" : "voice";

        _db.Messages.Add(new Message
        {
            SenderId = me,
            ReceiverId = friendId,
            Content = $"📞 Join my {kind} call \"{room.Title}\": {link}"
        });
        await _db.SaveChangesAsync();
    }

    private async Task<bool> IsFriendAsync(int me, int otherId) =>
        otherId != me && await _db.Friendships.AnyAsync(f => f.Status == FriendStatus.Accepted &&
            ((f.RequesterId == me && f.ReceiverId == otherId) || (f.RequesterId == otherId && f.ReceiverId == me)));

    private async Task<List<int>> FriendIdsAsync(int me)
    {
        var rows = await _db.Friendships
            .Where(f => f.Status == FriendStatus.Accepted && (f.RequesterId == me || f.ReceiverId == me))
            .Select(f => new { f.RequesterId, f.ReceiverId }).ToListAsync();
        return rows.Select(f => f.RequesterId == me ? f.ReceiverId : f.RequesterId).Distinct().ToList();
    }

    // a code like abc-defg-hjk (no confusing letters)
    private static string NewCode()
    {
        const string letters = "abcdefghjkmnpqrstuvwxyz23456789";
        string Part(int n) => new string(Enumerable.Range(0, n).Select(_ => letters[RandomNumberGenerator.GetInt32(letters.Length)]).ToArray());
        return $"{Part(3)}-{Part(4)}-{Part(3)}";
    }
}
