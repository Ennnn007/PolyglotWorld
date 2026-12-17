using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Services;
using PolyglotWorld.Models;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

/// <summary>Customer service desk for the admin.</summary>
[Authorize(Roles = "Admin")]
public class SupportAdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly INotifier _notifier;

    public SupportAdminController(AppDbContext db, INotifier notifier)
    {
        _db = db;
        _notifier = notifier;
    }

    private int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public async Task<IActionResult> Index(string? status, string? category)
    {
        var query = _db.SupportTickets.Include(t => t.User).Include(t => t.Replies).AsQueryable();

        if (Enum.TryParse<TicketStatus>(status, true, out var st)) query = query.Where(t => t.Status == st);
        else status = null;

        if (Enum.TryParse<TicketCategory>(category, true, out var cat)) query = query.Where(t => t.Category == cat);
        else category = null;

        var counts = await _db.SupportTickets.GroupBy(t => t.Status)
            .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);

        return View(new SupportAdminIndexViewModel
        {
            Status = status,
            Category = category,
            Counts = counts,
            // tickets that wait for the team first, then the newest
            Tickets = (await query.ToListAsync())
                .OrderBy(t => t.Status == TicketStatus.Open ? 0 : t.Status == TicketStatus.InProgress ? 1 : 2)
                .ThenByDescending(t => t.UpdatedAt).ToList()
        });
    }

    public async Task<IActionResult> Ticket(int id)
    {
        var ticket = await _db.SupportTickets.Include(t => t.User).FirstOrDefaultAsync(t => t.Id == id);
        if (ticket == null) return NotFound();

        var replies = await _db.TicketReplies.Include(r => r.User)
            .Where(r => r.TicketId == id).OrderBy(r => r.CreatedAt).ToListAsync();

        return View(new TicketDetailsViewModel { Ticket = ticket, Replies = replies, IsAdminView = true });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(int id, string? content, TicketStatus status)
    {
        var ticket = await _db.SupportTickets.FirstOrDefaultAsync(t => t.Id == id);
        if (ticket == null) return NotFound();

        content = content?.Trim();
        if (string.IsNullOrEmpty(content))
        {
            TempData["Error"] = "Please write a reply first.";
        }
        else if (content.Length > 1000)
        {
            TempData["Error"] = "A reply can be up to 1000 characters.";
        }
        else
        {
            _db.TicketReplies.Add(new TicketReply { TicketId = id, UserId = CurrentUserId, IsStaff = true, Content = content });
            ticket.Status = status;
            ticket.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            var owner = await _db.Users.FindAsync(ticket.UserId);
            if (owner != null) _notifier.SupportReplied(owner, ticket, content);

            TempData["Success"] = "Reply sent.";
        }
        return RedirectToAction(nameof(Ticket), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, TicketStatus status)
    {
        var ticket = await _db.SupportTickets.FirstOrDefaultAsync(t => t.Id == id);
        if (ticket == null) return NotFound();

        ticket.Status = status;
        ticket.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Ticket marked as {status}.";
        return RedirectToAction(nameof(Ticket), new { id });
    }
}
