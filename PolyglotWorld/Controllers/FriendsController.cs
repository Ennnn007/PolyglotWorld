using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Services;
using PolyglotWorld.Models;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

[Authorize(Roles = "Learner")]
public class FriendsController : Controller
{
    private const int FreeSuggestions = 10;
    private const int VipSuggestions = 60;

    private readonly AppDbContext _db;
    private readonly INotifier _notifier;

    public FriendsController(AppDbContext db, INotifier notifier)
    {
        _db = db;
        _notifier = notifier;
    }

    private int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    // ---------------- main page: friends / requests / find partners ----------------
    public async Task<IActionResult> Index(string? tab, string? q)
    {
        q = q?.Trim();
        if (!string.IsNullOrEmpty(q)) tab = "find";   // searching always shows the results
        tab = tab == "requests" || tab == "find" || tab == "blocked" ? tab : "friends";
        var me = CurrentUserId;

        var meUser = await _db.Users.FindAsync(me);
        var vm = new FriendsIndexViewModel { Tab = tab, Query = q, MyPublicId = meUser?.PublicId };

        var myLanguages = await _db.UserLanguages.Include(x => x.Language).Where(x => x.UserId == me).ToListAsync();
        vm.HasLanguages = myLanguages.Any();

        // every relationship that involves me
        var rows = await _db.Friendships.Include(f => f.Requester).Include(f => f.Receiver)
            .Where(f => f.RequesterId == me || f.ReceiverId == me).ToListAsync();

        if (tab == "friends" || tab == "requests")
        {
            var otherIds = rows.Select(f => f.RequesterId == me ? f.ReceiverId : f.RequesterId).Distinct().ToList();
            var langs = await _db.UserLanguages.Include(x => x.Language)
                .Where(x => otherIds.Contains(x.UserId)).ToListAsync();

            FriendRowViewModel Row(Friendship f)
            {
                var other = f.RequesterId == me ? f.Receiver! : f.Requester!;
                return new FriendRowViewModel
                {
                    FriendshipId = f.Id,
                    User = other,
                    Languages = langs.Where(l => l.UserId == other.Id).ToList(),
                    Since = f.CreatedAt
                };
            }

            vm.Friends = rows.Where(f => f.Status == FriendStatus.Accepted && !Blocked(f, me))
                             .Select(Row).OrderBy(r => r.User.Username).ToList();
            vm.Incoming = rows.Where(f => f.Status == FriendStatus.Pending && f.ReceiverId == me && !Blocked(f, me))
                              .Select(Row).OrderByDescending(r => r.Since).ToList();
            vm.Outgoing = rows.Where(f => f.Status == FriendStatus.Pending && f.RequesterId == me && !Blocked(f, me))
                              .Select(Row).OrderByDescending(r => r.Since).ToList();
        }
        else if (tab == "blocked")
        {
            var blocks = await _db.UserBlocks.Include(x => x.Blocked)
                .Where(x => x.BlockerId == me).OrderByDescending(x => x.CreatedAt).ToListAsync();
            vm.Blocked = blocks.Where(x => x.Blocked != null)
                .Select(x => new BlockedRowViewModel { User = x.Blocked!, Since = x.CreatedAt }).ToList();
        }
        else
        {
            vm.IsVip = meUser?.IsVip == true;
            if (!string.IsNullOrEmpty(q))
            {
                // searching for my own ID or my own name: tell the user instead of "not found"
                var term = q.TrimStart('#').Trim();
                vm.SearchedSelf = meUser != null &&
                    (term == meUser.PublicId || string.Equals(term, meUser.Username, StringComparison.OrdinalIgnoreCase));
                vm.SearchResults = await BuildSearchAsync(me, q, myLanguages, rows);
            }
            else
                vm.Suggestions = await BuildSuggestionsAsync(me, myLanguages, rows, vm.IsVip);
        }

        return View(vm);
    }

    // ---------------- send a friend request ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SendRequest(int id, string? returnUrl)
    {
        var me = CurrentUserId;
        if (id == me)
        {
            TempData["Error"] = "You cannot add yourself.";
            return BackTo(returnUrl, "find");
        }

        var target = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.Role == UserRole.Learner && !u.IsBlocked);
        if (target == null) return NotFound();

        if (await _db.UserBlocks.AnyAsync(x => x.BlockerId == me && x.BlockedId == id))
        {
            TempData["Error"] = $"You blocked {target.Username}. Unblock them first if you want to add them.";
            return BackTo(returnUrl, "find");
        }
        if (await _db.UserBlocks.AnyAsync(x => x.BlockerId == id && x.BlockedId == me))
        {
            TempData["Error"] = "You cannot send a friend request to this person.";   // we do not say who blocked whom
            return BackTo(returnUrl, "find");
        }

        var existing = await _db.Friendships.FirstOrDefaultAsync(f =>
            (f.RequesterId == me && f.ReceiverId == id) || (f.RequesterId == id && f.ReceiverId == me));

        string? notify = null;   // which email to send after saving

        if (existing == null)
        {
            _db.Friendships.Add(new Friendship { RequesterId = me, ReceiverId = id, Status = FriendStatus.Pending });
            notify = "request";
            TempData["Success"] = $"Friend request sent to {target.Username}.";
        }
        else if (existing.Status == FriendStatus.Accepted)
        {
            TempData["Error"] = $"You and {target.Username} are already friends.";
        }
        else if (existing.Status == FriendStatus.Pending)
        {
            if (existing.RequesterId == me)
            {
                TempData["Error"] = "You already sent a request to this person.";
            }
            else
            {
                // they asked me first, so adding them back means accepting
                existing.Status = FriendStatus.Accepted;
                notify = "accepted";
                TempData["Success"] = $"You and {target.Username} are now friends!";
            }
        }
        else // declined
        {
            if (existing.RequesterId == me)
            {
                TempData["Error"] = $"{target.Username} declined your earlier request.";
            }
            else
            {
                // I declined them before; now I am the one asking
                existing.RequesterId = me;
                existing.ReceiverId = id;
                existing.Status = FriendStatus.Pending;
                existing.CreatedAt = DateTime.UtcNow;
                notify = "request";
                TempData["Success"] = $"Friend request sent to {target.Username}.";
            }
        }

        await _db.SaveChangesAsync();

        var myName = User.Identity?.Name ?? "Someone";
        if (notify == "request") _notifier.FriendRequestReceived(target, myName);
        else if (notify == "accepted") _notifier.FriendRequestAccepted(target, myName);

        return BackTo(returnUrl, "find");
    }

    // ---------------- accept / decline a request I received ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Respond(int id, bool accept, string? returnUrl)
    {
        var me = CurrentUserId;
        var request = await _db.Friendships.Include(f => f.Requester)
            .FirstOrDefaultAsync(f => f.Id == id && f.ReceiverId == me && f.Status == FriendStatus.Pending);
        if (request == null) return NotFound();

        request.Status = accept ? FriendStatus.Accepted : FriendStatus.Declined;
        await _db.SaveChangesAsync();

        if (accept && request.Requester != null)
            _notifier.FriendRequestAccepted(request.Requester, User.Identity?.Name ?? "Someone");

        TempData["Success"] = accept
            ? $"You and {request.Requester?.Username} are now friends!"
            : "Request declined.";
        return BackTo(returnUrl, "requests");
    }

    // ---------------- cancel a request I sent ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? returnUrl)
    {
        var me = CurrentUserId;
        var request = await _db.Friendships
            .FirstOrDefaultAsync(f => f.Id == id && f.RequesterId == me && f.Status == FriendStatus.Pending);
        if (request == null) return NotFound();

        _db.Friendships.Remove(request);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Request cancelled.";
        return BackTo(returnUrl, "requests");
    }

    // ---------------- remove a friend ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int id, string? returnUrl)
    {
        var me = CurrentUserId;
        var friendship = await _db.Friendships
            .FirstOrDefaultAsync(f => f.Id == id && f.Status == FriendStatus.Accepted && (f.RequesterId == me || f.ReceiverId == me));
        if (friendship == null) return NotFound();

        _db.Friendships.Remove(friendship);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Friend removed.";
        return BackTo(returnUrl, "friends");
    }

    // ---------------- block a person: removes the friendship and stops requests and messages ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Block(int id, string? returnUrl)
    {
        var me = CurrentUserId;
        if (id == me)
        {
            TempData["Error"] = "You cannot block yourself.";
            return BackTo(returnUrl, "friends");
        }

        var target = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.Role == UserRole.Learner);
        if (target == null) return NotFound();

        if (!await _db.UserBlocks.AnyAsync(x => x.BlockerId == me && x.BlockedId == id))
            _db.UserBlocks.Add(new UserBlock { BlockerId = me, BlockedId = id });

        // no longer friends (this also stops chat and calls, because those need a friendship)
        var links = await _db.Friendships
            .Where(x => (x.RequesterId == me && x.ReceiverId == id) || (x.RequesterId == id && x.ReceiverId == me))
            .ToListAsync();
        _db.Friendships.RemoveRange(links);

        // their old unread messages must not keep a red badge on my menu
        var unread = await _db.Messages.Where(m => m.SenderId == id && m.ReceiverId == me && !m.IsRead).ToListAsync();
        foreach (var m in unread) m.IsRead = true;

        await _db.SaveChangesAsync();

        TempData["Success"] = $"{target.Username} is blocked. They cannot add you or message you any more. You can unblock them in Friends > Blocked.";
        return BackTo(returnUrl, "blocked");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Unblock(int id, string? returnUrl)
    {
        var me = CurrentUserId;
        var row = await _db.UserBlocks.FirstOrDefaultAsync(x => x.BlockerId == me && x.BlockedId == id);
        if (row == null) return NotFound();

        _db.UserBlocks.Remove(row);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Unblocked. You are not friends yet: send a new friend request if you want to chat again.";
        return BackTo(returnUrl, "blocked");
    }

    // ---------------- helpers ----------------
    // everyone who is blocked by me or has blocked me (they are hidden from my suggestions and search)
    private async Task<List<int>> BlockedEitherWayAsync(int me)
    {
        var rows = await _db.UserBlocks.Where(x => x.BlockerId == me || x.BlockedId == me)
            .Select(x => new { x.BlockerId, x.BlockedId }).ToListAsync();
        return rows.Select(x => x.BlockerId == me ? x.BlockedId : x.BlockerId).Distinct().ToList();
    }

    private static bool Blocked(Friendship f, int me) =>
        (f.RequesterId == me ? f.Receiver : f.Requester)?.IsBlocked == true;

    // Learners who speak what I am learning and / or who are learning what I speak
    private async Task<List<PartnerSuggestionViewModel>> BuildSuggestionsAsync(int me, List<UserLanguage> myLanguages, List<Friendship> myRelations, bool isVip)
    {
        var related = myRelations.Select(f => f.RequesterId == me ? f.ReceiverId : f.RequesterId).ToHashSet();

        var candidates = await _db.Users
            .Where(u => u.Role == UserRole.Learner && !u.IsBlocked && u.Id != me)
            .ToListAsync();
        var hidden = await BlockedEitherWayAsync(me);
        candidates = candidates.Where(u => !related.Contains(u.Id) && !hidden.Contains(u.Id)).ToList();

        var ids = candidates.Select(u => u.Id).ToList();
        var theirLanguages = await _db.UserLanguages.Include(x => x.Language)
            .Where(x => ids.Contains(x.UserId)).ToListAsync();

        var iLearn = myLanguages.Where(x => x.IsLearning).Select(x => x.LanguageId).ToHashSet();
        var iSpeak = myLanguages.Where(x => !x.IsLearning).Select(x => x.LanguageId).ToHashSet();

        var list = new List<PartnerSuggestionViewModel>();
        foreach (var user in candidates)
        {
            var langs = theirLanguages.Where(l => l.UserId == user.Id).ToList();

            list.Add(new PartnerSuggestionViewModel
            {
                User = user,
                Languages = langs,
                CanHelpMeWith = langs.Where(l => !l.IsLearning && iLearn.Contains(l.LanguageId)).Select(l => l.Language!).ToList(),
                IcanHelpWith = langs.Where(l => l.IsLearning && iSpeak.Contains(l.LanguageId)).Select(l => l.Language!).ToList()
            });
        }

        return list.OrderByDescending(s => s.Score).ThenByDescending(s => s.User.Xp).Take(isVip ? VipSuggestions : FreeSuggestions).ToList();
    }

    // Search by random ID (with or without #) or by part of the name
    private async Task<List<PartnerSuggestionViewModel>> BuildSearchAsync(int me, string query, List<UserLanguage> myLanguages, List<Friendship> myRelations)
    {
        var term = query.TrimStart('#').Trim();
        if (term.Length == 0) return new List<PartnerSuggestionViewModel>();

        var hiddenIds = await BlockedEitherWayAsync(me);
        var users = await _db.Users
            .Where(u => u.Role == UserRole.Learner && !u.IsBlocked && u.Id != me && !hiddenIds.Contains(u.Id)
                        && (u.PublicId == term || u.Username.Contains(term)))
            .OrderBy(u => u.Username).Take(20).ToListAsync();

        var ids = users.Select(u => u.Id).ToList();
        var theirLanguages = await _db.UserLanguages.Include(x => x.Language)
            .Where(x => ids.Contains(x.UserId)).ToListAsync();

        var iLearn = myLanguages.Where(x => x.IsLearning).Select(x => x.LanguageId).ToHashSet();
        var iSpeak = myLanguages.Where(x => !x.IsLearning).Select(x => x.LanguageId).ToHashSet();

        var list = new List<PartnerSuggestionViewModel>();
        foreach (var user in users)
        {
            var langs = theirLanguages.Where(l => l.UserId == user.Id).ToList();
            var link = myRelations.FirstOrDefault(f => f.RequesterId == user.Id || f.ReceiverId == user.Id);

            list.Add(new PartnerSuggestionViewModel
            {
                User = user,
                Languages = langs,
                CanHelpMeWith = langs.Where(l => !l.IsLearning && iLearn.Contains(l.LanguageId)).Select(l => l.Language!).ToList(),
                IcanHelpWith = langs.Where(l => l.IsLearning && iSpeak.Contains(l.LanguageId)).Select(l => l.Language!).ToList(),
                FriendshipId = link?.Id ?? 0,
                Relation = link == null ? "none"
                         : link.Status == FriendStatus.Accepted ? "friend"
                         : link.Status == FriendStatus.Pending ? (link.RequesterId == me ? "sent" : "received")
                         : "none"
            });
        }
        return list;
    }

    private IActionResult BackTo(string? returnUrl, string tab) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? Redirect(returnUrl)
            : RedirectToAction(nameof(Index), new { tab });
}
