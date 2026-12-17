using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;

namespace PolyglotWorld.Components;

/// <summary>Shows how many unread messages the logged-in learner has.</summary>
public class ChatBadgeViewComponent : ViewComponent
{
    private readonly AppDbContext _db;

    public ChatBadgeViewComponent(AppDbContext db) => _db = db;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var count = 0;
        var principal = UserClaimsPrincipal;

        if (principal.IsInRole("Learner") && int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var me))
        {
            count = await _db.Messages.CountAsync(m => m.ReceiverId == me && !m.IsRead && !m.Sender!.IsBlocked);
        }
        return View(count);
    }
}
