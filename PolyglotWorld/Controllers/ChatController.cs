using Azure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.Services;
using PolyglotWorld.ViewModels;
using System.Security.Claims;

namespace PolyglotWorld.Controllers;

/// <summary>Private messages. Only friends can chat with each other.</summary>
[Authorize(Roles = "Learner")]
public class ChatController : Controller
{
    private const int MaxMessagesShown = 200;

    private readonly AppDbContext _db;

    public ChatController(AppDbContext db) => _db = db;

    private int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    // ---------------- inbox: one row per friend ----------------
    public async Task<IActionResult> Index()
    {
        var me = CurrentUserId;

        var friendships = await _db.Friendships.Include(f => f.Requester).Include(f => f.Receiver)
            .Where(f => f.Status == FriendStatus.Accepted && (f.RequesterId == me || f.ReceiverId == me))
            .ToListAsync();

        var friends = friendships
            .Select(f => f.RequesterId == me ? f.Receiver! : f.Requester!)
            .Where(u => !u.IsBlocked)
            .DistinctBy(u => u.Id)
            .ToList();

        var friendIds = friends.Select(u => u.Id).ToList();

        var messages = await _db.Messages
            .Where(m => (m.SenderId == me && friendIds.Contains(m.ReceiverId) && !m.HiddenForSender)
                     || (m.ReceiverId == me && friendIds.Contains(m.SenderId) && !m.HiddenForReceiver))
            .OrderByDescending(m => m.SentAt)
            .ToListAsync();

        var rows = friends.Select(friend => new ConversationRowViewModel
        {
            Friend = friend,
            Last = messages.FirstOrDefault(m => m.SenderId == friend.Id || m.ReceiverId == friend.Id),
            Unread = messages.Count(m => m.SenderId == friend.Id && m.ReceiverId == me && !m.IsRead)
        })
        .OrderByDescending(r => r.Last?.SentAt ?? DateTime.MinValue)
        .ThenBy(r => r.Friend.Username)
        .ToList();

        return View(new ChatIndexViewModel { Conversations = rows });
    }

    // ---------------- one conversation ----------------
    public async Task<IActionResult> With(int id)
    {
        var me = CurrentUserId;
        var friend = await GetFriendAsync(me, id);
        if (friend == null)
        {
            TempData["Error"] = "You can only chat with your friends.";
            return RedirectToAction("Index", "Friends");
        }

        // everything they sent me is now read
        var unread = await _db.Messages.Where(m => m.SenderId == id && m.ReceiverId == me && !m.IsRead).ToListAsync();
        if (unread.Any())
        {
            foreach (var m in unread) m.IsRead = true;
            await _db.SaveChangesAsync();
        }

        var messages = await _db.Messages
            .Where(m => (m.SenderId == me && m.ReceiverId == id && !m.HiddenForSender)
                     || (m.SenderId == id && m.ReceiverId == me && !m.HiddenForReceiver))
            .OrderByDescending(m => m.Id).Take(MaxMessagesShown)
            .ToListAsync();
        messages.Reverse();

        return View(new ChatViewModel { Friend = friend, Messages = messages, CurrentUserId = me });
    }

    // ---------------- send ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Send(int id, string? content)
    {
        var me = CurrentUserId;
        var friend = await GetFriendAsync(me, id);
        if (friend == null)
        {
            TempData["Error"] = "You can only chat with your friends.";
            return RedirectToAction("Index", "Friends");
        }

        var meUser = await _db.Users.FirstOrDefaultAsync(u => u.Id == me);
        if (meUser != null && Moderation.IsMuted(meUser))
        {
            TempData["Error"] = Moderation.MutedText(meUser);
            return RedirectToAction(nameof(With), new { id });
        }

        content = content?.Trim();
        if (string.IsNullOrEmpty(content))
        {
            TempData["Error"] = "Please write a message first.";
        }
        else if (content.Length > 1000)
        {
            TempData["Error"] = "A message can be up to 1000 characters.";
        }
        else
        {
            // bad words become ****
            var clean = Moderation.Clean(content, out var bad);
            _db.Messages.Add(new Message { SenderId = me, ReceiverId = id, Content = clean });

            string? muteLength = bad && meUser != null ? Moderation.Punish(meUser) : null;
            await _db.SaveChangesAsync();

            if (muteLength != null)
                TempData["Error"] = $"Inappropriate words were hidden as ****. You are now muted for {muteLength}: you cannot post, comment or send messages until then.";
        }
        return RedirectToAction(nameof(With), new { id });
    }

    // ---------------- edit one of my messages (called from the chat page, answers with JSON) ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditMessage(int id, string? content)
    {
        var me = CurrentUserId;
        var msg = await _db.Messages.FirstOrDefaultAsync(m => m.Id == id && m.SenderId == me);
        if (msg == null || msg.IsDeleted || msg.HiddenForSender)
            return Json(new { ok = false, error = "This message cannot be edited." });

        if (await GetFriendAsync(me, msg.ReceiverId) == null)
            return Json(new { ok = false, error = "You can only chat with your friends." });

        var meUser = await _db.Users.FirstOrDefaultAsync(u => u.Id == me);
        if (meUser != null && Moderation.IsMuted(meUser))
            return Json(new { ok = false, error = Moderation.MutedText(meUser) });

        content = content?.Trim();
        if (string.IsNullOrEmpty(content))
            return Json(new { ok = false, error = "A message cannot be empty. Use Delete if you want to remove it." });
        if (content.Length > 1000)
            return Json(new { ok = false, error = "A message can be up to 1000 characters." });

        // nothing changed, so nothing to save
        if (content == msg.Content)
            return Json(new { ok = true, text = msg.Content, edited = msg.EditedAt != null });

        // bad words become **** (same rule as sending)
        var clean = Moderation.Clean(content, out var bad);
        msg.Content = clean;
        msg.EditedAt = DateTime.UtcNow;

        string? muteLength = bad && meUser != null ? Moderation.Punish(meUser) : null;
        await _db.SaveChangesAsync();

        string? warning = muteLength == null ? null
            : $"Inappropriate words were hidden as ****. You are now muted for {muteLength}: you cannot post, comment or send messages until then.";
        return Json(new { ok = true, text = clean, edited = true, warning });
    }

    // ---------------- delete one message ----------------
    // my own message  -> deleted for everyone (both people see "This message was deleted")
    // their message  -> hidden for me only
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMessage(int id)
    {
        var me = CurrentUserId;
        var msg = await _db.Messages.FirstOrDefaultAsync(m => m.Id == id && (m.SenderId == me || m.ReceiverId == me));
        if (msg == null) return Json(new { ok = false, error = "Message not found." });

        if (msg.SenderId == me)
        {
            msg.IsDeleted = true;
            msg.Content = "";
            msg.EditedAt = DateTime.UtcNow;   // lets the other person's page notice the change
            msg.IsRead = true;                // a deleted message must not keep an unread badge alive
        }
        else
        {
            msg.HiddenForReceiver = true;
            msg.IsRead = true;
            if (msg.HiddenForSender) _db.Messages.Remove(msg);   // nobody can see it any more
        }

        await _db.SaveChangesAsync();
        return Json(new { ok = true });
    }

    // ---------------- delete the whole chat (only for me; the friend keeps their copy) ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteChat(int id)
    {
        var me = CurrentUserId;
        if (id == me) return RedirectToAction(nameof(Index));

        var messages = await _db.Messages
            .Where(m => (m.SenderId == me && m.ReceiverId == id) || (m.SenderId == id && m.ReceiverId == me))
            .ToListAsync();

        foreach (var m in messages)
        {
            if (m.SenderId == me)
            {
                m.HiddenForSender = true;
            }
            else
            {
                m.HiddenForReceiver = true;
                m.IsRead = true;
            }
        }

        // messages that both people deleted are not needed in the database any more
        _db.Messages.RemoveRange(messages.Where(m => m.HiddenForSender && m.HiddenForReceiver));
        await _db.SaveChangesAsync();

        TempData["Success"] = "Chat deleted. Only you no longer see it: your friend still has their copy.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- the page asks every few seconds: "anything new (or changed) from my friend?" ----------------
    // after = id of the newest message the page already shows, since = server time (ticks) of the last check
    [HttpGet]
    public async Task<IActionResult> Poll(int id, int after, long since = 0)
    {
        var me = CurrentUserId;
        var now = DateTime.UtcNow;

        if (await GetFriendAsync(me, id) == null)
            return Json(new { items = Array.Empty<object>(), updates = Array.Empty<object>(), now = now.Ticks });

        // brand new messages
        var incoming = await _db.Messages
            .Where(m => m.SenderId == id && m.ReceiverId == me && m.Id > after && !m.HiddenForReceiver)
            .OrderBy(m => m.Id).ToListAsync();

        foreach (var m in incoming) m.IsRead = true;
        if (incoming.Any()) await _db.SaveChangesAsync();

        var items = incoming.Select(m => new
        {
            id = m.Id,
            text = m.IsDeleted ? "" : m.Content,
            deleted = m.IsDeleted,
            edited = m.EditedAt != null && !m.IsDeleted,
            time = m.SentAt.ToLocalTime().ToString("dd MMM HH:mm")
        }).ToList();

        // older messages of my friend that were edited or deleted since the last check
        var updates = new List<object>();
        if (since > 0 && since < DateTime.MaxValue.Ticks)
        {
            var sinceTime = new DateTime(since, DateTimeKind.Utc);
            var changed = await _db.Messages
                .Where(m => m.SenderId == id && m.ReceiverId == me && m.Id <= after && !m.HiddenForReceiver
                            && m.EditedAt != null && m.EditedAt > sinceTime)
                .ToListAsync();

            updates = changed.Select(m => (object)new
            {
                id = m.Id,
                text = m.IsDeleted ? "" : m.Content,
                deleted = m.IsDeleted,
                edited = !m.IsDeleted
            }).ToList();
        }

        return Json(new { items, updates, now = now.Ticks });
    }

    // ---------------- helper: the other person, but only when we are friends ----------------
    private async Task<Models.User?> GetFriendAsync(int me, int otherId)
    {
        if (otherId == me) return null;

        var isFriend = await _db.Friendships.AnyAsync(f => f.Status == FriendStatus.Accepted &&
            ((f.RequesterId == me && f.ReceiverId == otherId) || (f.RequesterId == otherId && f.ReceiverId == me)));
        if (!isFriend) return null;

        return await _db.Users.FirstOrDefaultAsync(u => u.Id == otherId && !u.IsBlocked);
    }
}
