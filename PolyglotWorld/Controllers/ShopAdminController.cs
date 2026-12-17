using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

[Authorize(Roles = "Admin")]
public class ShopAdminController : Controller
{
    private readonly AppDbContext _db;

    public ShopAdminController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var vm = new ShopAdminIndexViewModel
        {
            Items = await _db.ShopItems.OrderBy(i => i.ItemType).ThenBy(i => i.GemPrice).ToListAsync(),
            PurchaseCounts = await _db.Purchases.GroupBy(p => p.ShopItemId)
                                      .ToDictionaryAsync(g => g.Key, g => g.Count()),
            Recent = await _db.Purchases.Include(p => p.User).Include(p => p.ShopItem)
                              .OrderByDescending(p => p.PurchasedAt).Take(15).ToListAsync(),
            TotalGemsSpent = await _db.Purchases.SumAsync(p => (int?)p.GemsSpent) ?? 0
        };
        return View(vm);
    }

    [HttpGet]
    public IActionResult Create() => View(new ShopItemFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ShopItemFormViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var name = vm.Name.Trim();
        if (await _db.ShopItems.AnyAsync(i => i.Name == name))
        {
            ModelState.AddModelError(nameof(vm.Name), "An item with this name already exists.");
            return View(vm);
        }

        _db.ShopItems.Add(new ShopItem
        {
            Name = name,
            Description = vm.Description?.Trim(),
            ItemType = vm.ItemType,
            GemPrice = vm.GemPrice,
            IsActive = vm.IsActive
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Shop item \"{name}\" was added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _db.ShopItems.FindAsync(id);
        if (item == null) return NotFound();

        return View(new ShopItemFormViewModel
        {
            Id = item.Id,
            Name = item.Name,
            Description = item.Description,
            ItemType = item.ItemType,
            GemPrice = item.GemPrice,
            IsActive = item.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ShopItemFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();
        if (!ModelState.IsValid) return View(vm);

        var item = await _db.ShopItems.FindAsync(id);
        if (item == null) return NotFound();

        var name = vm.Name.Trim();
        if (await _db.ShopItems.AnyAsync(i => i.Name == name && i.Id != id))
        {
            ModelState.AddModelError(nameof(vm.Name), "An item with this name already exists.");
            return View(vm);
        }

        item.Name = name;
        item.Description = vm.Description?.Trim();
        item.ItemType = vm.ItemType;
        item.GemPrice = vm.GemPrice;
        item.IsActive = vm.IsActive;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Shop item \"{name}\" was updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var item = await _db.ShopItems.FindAsync(id);
        if (item == null) return NotFound();

        item.IsActive = !item.IsActive;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"\"{item.Name}\" is now {(item.IsActive ? "available" : "hidden")} in the shop.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _db.ShopItems.FindAsync(id);
        if (item == null) return NotFound();

        ViewData["PurchaseCount"] = await _db.Purchases.CountAsync(p => p.ShopItemId == id);
        return View(item);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await _db.ShopItems.FindAsync(id);
        if (item == null) return NotFound();

        var used = await _db.Purchases.AnyAsync(p => p.ShopItemId == id)
                   || await _db.UserItems.AnyAsync(x => x.ShopItemId == id);
        if (used)
        {
            TempData["Error"] = $"\"{item.Name}\" has already been bought, so it cannot be deleted. Hide it instead.";
            return RedirectToAction(nameof(Index));
        }

        _db.ShopItems.Remove(item);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Shop item \"{item.Name}\" was deleted.";
        return RedirectToAction(nameof(Index));
    }
}
