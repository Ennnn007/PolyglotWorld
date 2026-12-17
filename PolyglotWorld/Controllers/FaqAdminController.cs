using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

/// <summary>The admin writes the help center articles.</summary>
[Authorize(Roles = "Admin")]
public class FaqAdminController : Controller
{
    private readonly AppDbContext _db;

    public FaqAdminController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var articles = await _db.FaqArticles.OrderBy(a => a.Category).ThenBy(a => a.SortOrder).ThenBy(a => a.Id).ToListAsync();
        return View(articles);
    }

    [HttpGet]
    public IActionResult Create() => View(new FaqFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FaqFormViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        _db.FaqArticles.Add(new FaqArticle
        {
            Category = vm.Category.Trim(),
            Question = vm.Question.Trim(),
            Answer = vm.Answer.Trim(),
            SortOrder = vm.SortOrder,
            IsPublished = vm.IsPublished
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Help article added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var a = await _db.FaqArticles.FindAsync(id);
        if (a == null) return NotFound();

        return View(new FaqFormViewModel
        {
            Id = a.Id,
            Category = a.Category,
            Question = a.Question,
            Answer = a.Answer,
            SortOrder = a.SortOrder,
            IsPublished = a.IsPublished
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, FaqFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();
        if (!ModelState.IsValid) return View(vm);

        var a = await _db.FaqArticles.FindAsync(id);
        if (a == null) return NotFound();

        a.Category = vm.Category.Trim();
        a.Question = vm.Question.Trim();
        a.Answer = vm.Answer.Trim();
        a.SortOrder = vm.SortOrder;
        a.IsPublished = vm.IsPublished;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Help article updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePublished(int id)
    {
        var a = await _db.FaqArticles.FindAsync(id);
        if (a == null) return NotFound();

        a.IsPublished = !a.IsPublished;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var a = await _db.FaqArticles.FindAsync(id);
        if (a == null) return NotFound();

        _db.FaqArticles.Remove(a);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Help article deleted.";
        return RedirectToAction(nameof(Index));
    }
}
