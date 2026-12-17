using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

[Authorize(Roles = "Learner")]
public class ShopController : Controller
{
    private const int MaxHearts = 5;
    private const int MaxFreezes = 2;
    private const int MaxBoosters = 3;

    private readonly AppDbContext _db;

    public ShopController(AppDbContext db) => _db = db;

    private int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public async Task<IActionResult> Index()
    {
        var user = await _db.Users.FindAsync(CurrentUserId);
        if (user == null) return NotFound();

        var inventory = await _db.UserItems.Include(x => x.ShopItem)
            .Where(x => x.UserId == user.Id && x.Quantity > 0).ToListAsync();

        var items = await _db.ShopItems.Where(i => i.IsActive)
            .OrderBy(i => i.ItemType).ThenBy(i => i.GemPrice).ToListAsync();

        var vm = new ShopIndexViewModel
        {
            Gems = user.Gems,
            Hearts = user.Hearts,
            IsVip = user.IsVip,
            Inventory = inventory
        };

        foreach (var item in items)
        {
            var owned = inventory.Where(x => x.ShopItemId == item.Id).Sum(x => x.Quantity);
            var reason = Block(item, user, owned);
            vm.Items.Add(new ShopItemCardViewModel { Item = item, Owned = owned, CanBuy = reason == null, Reason = reason });
        }
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Buy(int id)
    {
        var user = await _db.Users.FindAsync(CurrentUserId);
        if (user == null) return Forbid();

        var item = await _db.ShopItems.FirstOrDefaultAsync(i => i.Id == id && i.IsActive);
        if (item == null)
        {
            TempData["Error"] = "This item is no longer available.";
            return RedirectToAction(nameof(Index));
        }

        var stock = await _db.UserItems.FirstOrDefaultAsync(x => x.UserId == user.Id && x.ShopItemId == item.Id);
        var reason = Block(item, user, stock?.Quantity ?? 0);
        if (reason != null)
        {
            TempData["Error"] = $"You cannot buy \"{item.Name}\" right now: {reason.ToLower()}.";
            return RedirectToAction(nameof(Index));
        }

        user.Gems -= item.GemPrice;

        if (item.ItemType == ShopItemType.ExtraHeart)
        {
            user.Hearts++;   // used straight away
        }
        else if (stock == null)
        {
            _db.UserItems.Add(new UserItem { UserId = user.Id, ShopItemId = item.Id, Quantity = 1 });
        }
        else
        {
            stock.Quantity++;
        }

        _db.Purchases.Add(new Purchase { UserId = user.Id, ShopItemId = item.Id, GemsSpent = item.GemPrice });
        await _db.SaveChangesAsync();

        TempData["Success"] = item.ItemType == ShopItemType.ExtraHeart
            ? $"❤️ +1 heart! You now have {user.Hearts}. ({item.GemPrice} 💎 spent)"
            : $"🛍️ You bought \"{item.Name}\" for {item.GemPrice} 💎.";
        return RedirectToAction(nameof(Index));
    }

    // Returns the reason why the item cannot be bought, or null when the purchase is allowed
    private static string? Block(ShopItem item, Models.User user, int owned)
    {
        if (user.Gems < item.GemPrice) return "Not enough gems";

        return item.ItemType switch
        {
            ShopItemType.StreakFreeze => owned >= MaxFreezes ? $"You can hold up to {MaxFreezes}" : null,
            ShopItemType.ExtraHeart => user.IsVip ? "VIP hearts are unlimited" : user.Hearts >= MaxHearts ? "Hearts are already full" : null,
            ShopItemType.XpBooster => owned >= MaxBoosters ? $"You can hold up to {MaxBoosters}" : null,
            _ => owned > 0 ? "Already owned" : null
        };
    }
}
