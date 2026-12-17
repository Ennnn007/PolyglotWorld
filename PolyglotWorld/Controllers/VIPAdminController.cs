using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Services;
using PolyglotWorld.Models;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

/// <summary>The admin manages VIP plans and members.</summary>
[Authorize(Roles = "Admin")]
public class VipAdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly INotifier _notifier;

    public VipAdminController(AppDbContext db, INotifier notifier)
    {
        _db = db;
        _notifier = notifier;
    }

    // members = "inactive" shows the learners whose VIP has ended
    public async Task<IActionResult> Index(string? members)
    {
        // the last subscription of every learner who is NOT VIP now
        var past = await _db.Subscriptions.Include(s => s.User)
            .Where(s => s.User != null && !s.User.IsVip)
            .OrderByDescending(s => s.EndDate).ToListAsync();

        var inactive = past.GroupBy(s => s.UserId).Select(g => g.First())
            .Select(s => new InactiveVipRow
            {
                UserId = s.UserId,
                Username = s.User!.Username,
                PlanName = s.PlanName,
                Months = s.Months,
                EndDate = s.EndDate,
                Status = s.Status == SubscriptionStatus.Cancelled ? SubscriptionStatus.Cancelled : SubscriptionStatus.Expired
            })
            .OrderByDescending(r => r.EndDate).ToList();

        return View(new VipAdminIndexViewModel
        {
            ShowInactive = members == "inactive",
            InactiveMembers = inactive,
            InactiveMembersCount = inactive.Count,
            ActiveMembers = await _db.Users.CountAsync(u => u.IsVip),
            TotalSubscriptions = await _db.Subscriptions.CountAsync(),
            Revenue = await _db.Subscriptions.Where(s => s.Source == "Purchase").SumAsync(s => (decimal?)s.AmountPaid) ?? 0m,
            Plans = await _db.VipPlans.OrderBy(p => p.SortOrder).ThenBy(p => p.Months).ToListAsync(),
            Members = await _db.Users.Where(u => u.IsVip).OrderBy(u => u.Username).ToListAsync(),
            Recent = await _db.Subscriptions.Include(s => s.User).OrderByDescending(s => s.CreatedAt).Take(15).ToListAsync()
        });
    }

    // ---------------- plans ----------------
    [HttpGet]
    public IActionResult CreatePlan() => View("PlanForm", new VipPlanFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreatePlan(VipPlanFormViewModel vm)
    {
        if (!ModelState.IsValid) return View("PlanForm", vm);

        _db.VipPlans.Add(new VipPlan
        {
            Name = vm.Name.Trim(),
            Description = vm.Description?.Trim(),
            Months = vm.Months,
            Price = vm.Price,
            SortOrder = vm.SortOrder,
            IsActive = vm.IsActive
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "VIP plan added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> EditPlan(int id)
    {
        var plan = await _db.VipPlans.FindAsync(id);
        if (plan == null) return NotFound();

        return View("PlanForm", new VipPlanFormViewModel
        {
            Id = plan.Id,
            Name = plan.Name,
            Description = plan.Description,
            Months = plan.Months,
            Price = plan.Price,
            SortOrder = plan.SortOrder,
            IsActive = plan.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPlan(int id, VipPlanFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();
        if (!ModelState.IsValid) return View("PlanForm", vm);

        var plan = await _db.VipPlans.FindAsync(id);
        if (plan == null) return NotFound();

        plan.Name = vm.Name.Trim();
        plan.Description = vm.Description?.Trim();
        plan.Months = vm.Months;
        plan.Price = vm.Price;
        plan.SortOrder = vm.SortOrder;
        plan.IsActive = vm.IsActive;
        await _db.SaveChangesAsync();

        TempData["Success"] = "VIP plan updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePlan(int id)
    {
        var plan = await _db.VipPlans.FindAsync(id);
        if (plan == null) return NotFound();

        plan.IsActive = !plan.IsActive;
        await _db.SaveChangesAsync();

        TempData["Success"] = plan.IsActive
            ? $"\"{plan.Name}\" is now on sale again."
            : $"\"{plan.Name}\" is now hidden. Learners cannot see or buy it.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePlan(int id)
    {
        var plan = await _db.VipPlans.FindAsync(id);
        if (plan == null) return NotFound();

        if (await _db.Subscriptions.AnyAsync(s => s.PlanId == id))
        {
            TempData["Error"] = "This plan has been bought before, so it cannot be deleted. Hide it instead.";
            return RedirectToAction(nameof(Index));
        }

        _db.VipPlans.Remove(plan);
        await _db.SaveChangesAsync();

        TempData["Success"] = "VIP plan deleted.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- members ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Grant(string? username, int months)
    {
        username = username?.Trim();
        if (string.IsNullOrEmpty(username) || months < 1 || months > 36)
        {
            TempData["Error"] = "Please enter a username and a number of months between 1 and 36.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username && u.Role == UserRole.Learner);
        if (user == null)
        {
            TempData["Error"] = $"No learner with the username \"{username}\" was found.";
            return RedirectToAction(nameof(Index));
        }

        var extending = user.IsVip && user.VipExpiry.HasValue && user.VipExpiry.Value > DateTime.UtcNow;
        var start = extending ? user.VipExpiry!.Value : DateTime.UtcNow;
        var end = start.AddMonths(months);

        _db.Subscriptions.Add(new Subscription
        {
            UserId = user.Id,
            PlanName = "Admin grant",
            Months = months,
            AmountPaid = 0m,
            StartDate = start,
            EndDate = end,
            Status = SubscriptionStatus.Active,
            Source = "Admin grant"
        });
        user.IsVip = true;
        user.VipExpiry = end;
        await _db.SaveChangesAsync();

        _notifier.VipGranted(user, months, end);

        TempData["Success"] = $"{user.Username} is now VIP until {end.ToLocalTime():dd MMM yyyy}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();

        user.IsVip = false;
        user.VipExpiry = null;

        var active = await _db.Subscriptions.Where(s => s.UserId == id && s.Status == SubscriptionStatus.Active).ToListAsync();
        foreach (var s in active) s.Status = SubscriptionStatus.Cancelled;

        await _db.SaveChangesAsync();

        _notifier.VipRevoked(user);

        TempData["Success"] = $"VIP removed from {user.Username}.";
        return RedirectToAction(nameof(Index));
    }
}
