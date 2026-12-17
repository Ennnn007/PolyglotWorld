using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

/// <summary>Any logged-in user can report a post, a comment or another user.</summary>
[Authorize]
public class ReportsController : Controller
{
    private readonly AppDbContext _db;

    public ReportsController(AppDbContext db) => _db = db;

    private int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    private sealed class Target
    {
        public int OwnerId { get; init; }
        public string Summary { get; init; } = "";
        public string ReturnUrl { get; init; } = "/";
    }

    [HttpGet]
    public async Task<IActionResult> Create(ReportTargetType type, int id, string? returnUrl)
    {
        var target = await FindTargetAsync(type, id);
        if (target == null) return NotFound();

        if (target.OwnerId == CurrentUserId)
        {
            TempData["Error"] = "You cannot report yourself or your own content.";
            return Redirect(Back(returnUrl, target.ReturnUrl));
        }

        return View(new ReportFormViewModel { Type = type, TargetId = id, TargetSummary = target.Summary, ReturnUrl = returnUrl });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReportFormViewModel vm)
    {
        var target = await FindTargetAsync(vm.Type, vm.TargetId);
        if (target == null) return NotFound();

        var me = CurrentUserId;
        if (target.OwnerId == me)
        {
            TempData["Error"] = "You cannot report yourself or your own content.";
            return Redirect(Back(vm.ReturnUrl, target.ReturnUrl));
        }

        vm.TargetSummary = target.Summary;
        if (!ModelState.IsValid) return View(vm);

        var already = await _db.Reports.AnyAsync(r => r.ReporterId == me && r.Type == vm.Type
                                                      && r.TargetId == vm.TargetId && r.Status == ReportStatus.Pending);
        if (already)
        {
            TempData["Error"] = "You already reported this. Our team will review it soon.";
            return Redirect(Back(vm.ReturnUrl, target.ReturnUrl));
        }

        _db.Reports.Add(new Report
        {
            ReporterId = me,
            Type = vm.Type,
            TargetId = vm.TargetId,
            TargetUserId = target.OwnerId,
            Reason = vm.Reason,
            Details = string.IsNullOrWhiteSpace(vm.Details) ? null : vm.Details.Trim()
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Thank you. Your report was sent and our team will review it.";
        return Redirect(Back(vm.ReturnUrl, target.ReturnUrl));
    }

    // go back to the page the learner came from (only pages of this website are allowed)
    private string Back(string? returnUrl, string fallback) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : fallback;

    // finds the reported thing and tells us who wrote it and where to go back to
    private async Task<Target?> FindTargetAsync(ReportTargetType type, int id)
    {
        switch (type)
        {
            case ReportTargetType.Post:
                var post = await _db.Posts.Include(p => p.User).FirstOrDefaultAsync(p => p.Id == id);
                if (post == null) return null;
                return new Target
                {
                    OwnerId = post.UserId,
                    Summary = $"Post \"{post.Title}\" by {post.User?.Username}",
                    ReturnUrl = Url.Action("Details", "Community", new { id = post.Id }) ?? "/"
                };

            case ReportTargetType.Comment:
                var comment = await _db.Comments.Include(c => c.User).FirstOrDefaultAsync(c => c.Id == id);
                if (comment == null) return null;
                var text = comment.Content.Length > 120 ? comment.Content.Substring(0, 120) + "..." : comment.Content;
                return new Target
                {
                    OwnerId = comment.UserId,
                    Summary = $"Comment by {comment.User?.Username}: \"{text}\"",
                    ReturnUrl = (Url.Action("Details", "Community", new { id = comment.PostId }) ?? "/") + "#comments"
                };

            default:
                var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.Role != UserRole.Admin);
                if (user == null) return null;
                return new Target
                {
                    OwnerId = user.Id,
                    Summary = $"User {user.Username}",
                    ReturnUrl = Url.Action("Details", "Profile", new { id = user.Id }) ?? "/"
                };
        }
    }
}
