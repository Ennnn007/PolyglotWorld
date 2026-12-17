using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;

namespace PolyglotWorld.Components;

/// <summary>Shows how many friend requests are waiting for the logged-in learner.</summary>
public class FriendBadgeViewComponent : ViewComponent
{
    private readonly AppDbContext _db;

    public FriendBadgeViewComponent(AppDbContext db) => _db = db;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var count = 0;
        var principal = UserClaimsPrincipal;

        if (principal.IsInRole("Learner") && int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var me))
        {
            count = await _db.Friendships.CountAsync(f =>
                f.ReceiverId == me && f.Status == FriendStatus.Pending && !f.Requester!.IsBlocked);
        }
        return View(count);
    }
}
