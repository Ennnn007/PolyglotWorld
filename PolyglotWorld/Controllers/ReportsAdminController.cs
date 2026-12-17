using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.Services;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

/// <summary>The admin reviews reports and decides what to do.</summary>
[Authorize(Roles = "Admin")]
public class ReportsAdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public ReportsAdminController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    private int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public async Task<IActionResult> Index(string? status)
    {
        status = status?.ToLowerInvariant() switch
        {
            "reviewed" => "reviewed",
            "dismissed" => "dismissed",
            "actiontaken" => "actiontaken",
            "all" => "all",
            _ => "pending"
        };

        var query = _db.Reports.Include(r => r.Reporter).AsQueryable();
        if (status != "all")
        {
            var wanted = status switch
            {
                "reviewed" => ReportStatus.Reviewed,
                "dismissed" => ReportStatus.Dismissed,
                "actiontaken" => ReportStatus.ActionTaken,
                _ => ReportStatus.Pending
            };
            query = query.Where(r => r.Status == wanted);
        }

        var reports = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
        var userIds = reports.Select(r => r.TargetUserId).Distinct().ToList();

        return View(new ReportsAdminIndexViewModel
        {
            Status = status,
            Reports = reports,
            Users = await _db.Users.Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id),
            Counts = await _db.Reports.GroupBy(r => r.Status).Select(g => new { g.Key, Count = g.Count() })
                                      .ToDictionaryAsync(x => x.Key, x => x.Count)
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var report = await _db.Reports.Include(r => r.Reporter).Include(r => r.ReviewedBy).FirstOrDefaultAsync(r => r.Id == id);
        if (report == null) return NotFound();

        var vm = new ReportDetailsViewModel
        {
            Report = report,
            TargetUser = await _db.Users.FirstOrDefaultAsync(u => u.Id == report.TargetUserId)
        };

        if (report.Type == ReportTargetType.Post)
            vm.Post = await _db.Posts.Include(p => p.User).FirstOrDefaultAsync(p => p.Id == report.TargetId);
        else if (report.Type == ReportTargetType.Comment)
            vm.Comment = await _db.Comments.Include(c => c.User).FirstOrDefaultAsync(c => c.Id == report.TargetId);

        vm.ContentMissing = (report.Type == ReportTargetType.Post && vm.Post == null)
                            || (report.Type == ReportTargetType.Comment && vm.Comment == null);
        return View(vm);
    }

    // decision: reviewed | dismiss | remove (delete the post or comment) | block (block the user)
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve(int id, string decision, string? note)
    {
        var report = await _db.Reports.FirstOrDefaultAsync(r => r.Id == id);
        if (report == null) return NotFound();

        var newStatus = ReportStatus.Reviewed;
        var message = "Report marked as reviewed.";

        switch (decision)
        {
            case "dismiss":
                newStatus = ReportStatus.Dismissed;
                message = "Report dismissed.";
                break;

            case "remove":
                if (report.Type == ReportTargetType.Post)
                {
                    var post = await _db.Posts.FirstOrDefaultAsync(p => p.Id == report.TargetId);
                    if (post != null)
                    {
                        var image = post.ImagePath;
                        _db.Posts.Remove(post);
                        await _db.SaveChangesAsync();
                        PostImageStorage.Delete(image, _env.WebRootPath);
                    }
                }
                else if (report.Type == ReportTargetType.Comment)
                {
                    var comment = await _db.Comments.FirstOrDefaultAsync(c => c.Id == report.TargetId);
                    if (comment != null)
                    {
                        _db.Comments.Remove(comment);
                        await _db.SaveChangesAsync();
                    }
                }
                else
                {
                    TempData["Error"] = "A user cannot be removed here. Use Block user instead.";
                    return RedirectToAction(nameof(Details), new { id });
                }
                newStatus = ReportStatus.ActionTaken;
                message = "The reported content was removed.";
                break;

            case "block":
                var target = await _db.Users.FirstOrDefaultAsync(u => u.Id == report.TargetUserId);
                if (target == null || target.Role == UserRole.Admin)
                {
                    TempData["Error"] = "This user cannot be blocked.";
                    return RedirectToAction(nameof(Details), new { id });
                }
                target.IsBlocked = true;
                newStatus = ReportStatus.ActionTaken;
                message = $"{target.Username} was blocked and can no longer log in.";
                break;
        }

        // close the report, and every other waiting report about the same thing
        var now = DateTime.UtcNow;
        var related = await _db.Reports.Where(r => r.Id == id ||
            (r.Status == ReportStatus.Pending && r.Type == report.Type && r.TargetId == report.TargetId)).ToListAsync();

        foreach (var r in related)
        {
            r.Status = newStatus;
            r.ReviewedById = CurrentUserId;
            r.ReviewedAt = now;
            if (r.Id == id) r.AdminNote = string.IsNullOrWhiteSpace(note) ? null : (note.Trim().Length > 500 ? note.Trim().Substring(0, 500) : note.Trim());
        }
        await _db.SaveChangesAsync();

        TempData["Success"] = message;
        return RedirectToAction(nameof(Index));
    }
}
