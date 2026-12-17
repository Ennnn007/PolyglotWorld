using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

/// <summary>Help center (FAQ) and the user's own support tickets.</summary>
[Authorize]
public class SupportController : Controller
{
    private readonly AppDbContext _db;

    public SupportController(AppDbContext db) => _db = db;

    private int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    // ---------------- help center: everybody can read it ----------------
    [AllowAnonymous]
    public async Task<IActionResult> Index(string? q)
    {
        var query = _db.FaqArticles.Where(a => a.IsPublished);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(a => a.Question.Contains(term) || a.Answer.Contains(term));
        }

        return View(new SupportIndexViewModel
        {
            Search = q,
            Articles = await query.OrderBy(a => a.Category).ThenBy(a => a.SortOrder).ThenBy(a => a.Id).ToListAsync()
        });
    }

    // ---------------- contact us ----------------
    [HttpGet]
    [Authorize(Roles = "Learner,Educator")]   // admin only reads and answers tickets, never writes them
    public IActionResult Create(TicketCategory? category)
    {
        return View(new TicketFormViewModel { Category = category ?? TicketCategory.Enquiry });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "Learner,Educator")]
    public async Task<IActionResult> Create(TicketFormViewModel vm)
    {
        // feedback needs a star rating; the other types never keep one
        if (vm.Category == TicketCategory.Feedback)
        {
            if (vm.Rating is null or < 1 or > 5)
                ModelState.AddModelError(nameof(vm.Rating), "Please choose 1 to 5 stars.");
        }
        else
        {
            vm.Rating = null;
            ModelState.Remove(nameof(vm.Rating));
        }

        if (!ModelState.IsValid) return View(vm);

        var ticket = new SupportTicket
        {
            UserId = CurrentUserId,
            Category = vm.Category,
            Rating = vm.Category == TicketCategory.Feedback ? vm.Rating : null,
            Subject = vm.Subject.Trim(),
            Message = vm.Message.Trim()
        };
        _db.SupportTickets.Add(ticket);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Thank you! Your message was sent. We will reply as soon as we can.";
        return RedirectToAction(nameof(Ticket), new { id = ticket.Id });
    }

    // ---------------- my tickets ----------------
    [Authorize(Roles = "Learner,Educator")]
    public async Task<IActionResult> My()
    {
        var me = CurrentUserId;
        var tickets = await _db.SupportTickets.Include(t => t.Replies)
            .Where(t => t.UserId == me).OrderByDescending(t => t.UpdatedAt).ToListAsync();
        return View(tickets);
    }

    public async Task<IActionResult> Ticket(int id)
    {
        var ticket = await _db.SupportTickets.Include(t => t.User).FirstOrDefaultAsync(t => t.Id == id);
        if (ticket == null) return NotFound();
        if (ticket.UserId != CurrentUserId) return Forbid();

        var replies = await _db.TicketReplies.Include(r => r.User)
            .Where(r => r.TicketId == id).OrderBy(r => r.CreatedAt).ToListAsync();

        return View(new TicketDetailsViewModel { Ticket = ticket, Replies = replies });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(int id, string? content)
    {
        var ticket = await _db.SupportTickets.FirstOrDefaultAsync(t => t.Id == id);
        if (ticket == null) return NotFound();
        if (ticket.UserId != CurrentUserId) return Forbid();

        content = content?.Trim();
        if (ticket.Status == TicketStatus.Closed)
        {
            TempData["Error"] = "This ticket is closed. Please open a new one.";
        }
        else if (string.IsNullOrEmpty(content))
        {
            TempData["Error"] = "Please write a message first.";
        }
        else if (content.Length > 1000)
        {
            TempData["Error"] = "A reply can be up to 1000 characters.";
        }
        else
        {
            _db.TicketReplies.Add(new TicketReply { TicketId = id, UserId = CurrentUserId, IsStaff = false, Content = content });
            ticket.Status = TicketStatus.Open;     // the support team has something new to read
            ticket.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Ticket), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Close(int id)
    {
        var ticket = await _db.SupportTickets.FirstOrDefaultAsync(t => t.Id == id);
        if (ticket == null) return NotFound();
        if (ticket.UserId != CurrentUserId) return Forbid();

        ticket.Status = TicketStatus.Closed;
        ticket.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Ticket closed.";
        return RedirectToAction(nameof(My));
    }
}
