using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;

namespace PolyglotWorld.Components;

/// <summary>Red numbers in the admin menu: open tickets and pending reports.</summary>
public class AdminBadgeViewComponent : ViewComponent
{
    private readonly AppDbContext _db;

    public AdminBadgeViewComponent(AppDbContext db) => _db = db;

    public async Task<IViewComponentResult> InvokeAsync(string kind)
    {
        var count = 0;
        if (UserClaimsPrincipal.IsInRole("Admin"))
        {
            count = kind == "reports"
                ? await _db.Reports.CountAsync(r => r.Status == ReportStatus.Pending)
                : await _db.SupportTickets.CountAsync(t => t.Status == TicketStatus.Open);
        }
        return View(count);
    }
}
