using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

[Authorize(Roles = "Admin")]
public class LanguagesController : Controller
{
    private readonly AppDbContext _db;

    public LanguagesController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var languages = await _db.Languages.Include(l => l.Courses).OrderBy(l => l.Name).ToListAsync();
        return View(languages);
    }

    [HttpGet]
    public IActionResult Create() => View(new LanguageFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LanguageFormViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var name = vm.Name.Trim();
        var code = vm.Code.Trim().ToLowerInvariant();

        if (await _db.Languages.AnyAsync(l => l.Name == name))
            ModelState.AddModelError(nameof(vm.Name), "This language already exists.");
        if (await _db.Languages.AnyAsync(l => l.Code == code))
            ModelState.AddModelError(nameof(vm.Code), "This language code is already used.");
        if (!ModelState.IsValid) return View(vm);

        _db.Languages.Add(new Language
        {
            Name = name,
            NativeName = vm.NativeName?.Trim(),
            Code = code,
            FlagEmoji = vm.FlagEmoji?.Trim(),
            IsActive = vm.IsActive
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Language \"{name}\" was added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var language = await _db.Languages.FindAsync(id);
        if (language == null) return NotFound();

        return View(new LanguageFormViewModel
        {
            Id = language.Id,
            Name = language.Name,
            NativeName = language.NativeName,
            Code = language.Code,
            FlagEmoji = language.FlagEmoji,
            IsActive = language.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, LanguageFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();
        if (!ModelState.IsValid) return View(vm);

        var language = await _db.Languages.FindAsync(id);
        if (language == null) return NotFound();

        var name = vm.Name.Trim();
        var code = vm.Code.Trim().ToLowerInvariant();

        if (await _db.Languages.AnyAsync(l => l.Name == name && l.Id != id))
            ModelState.AddModelError(nameof(vm.Name), "This language already exists.");
        if (await _db.Languages.AnyAsync(l => l.Code == code && l.Id != id))
            ModelState.AddModelError(nameof(vm.Code), "This language code is already used.");
        if (!ModelState.IsValid) return View(vm);

        language.Name = name;
        language.NativeName = vm.NativeName?.Trim();
        language.Code = code;
        language.FlagEmoji = vm.FlagEmoji?.Trim();
        language.IsActive = vm.IsActive;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Language \"{name}\" was updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var language = await _db.Languages.FindAsync(id);
        if (language == null) return NotFound();

        language.IsActive = !language.IsActive;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"\"{language.Name}\" is now {(language.IsActive ? "active" : "inactive")}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var language = await _db.Languages.Include(l => l.Courses).FirstOrDefaultAsync(l => l.Id == id);
        if (language == null) return NotFound();
        return View(language);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var language = await _db.Languages.FindAsync(id);
        if (language == null) return NotFound();

        var inUse = await _db.Courses.AnyAsync(c => c.LanguageId == id)
                    || await _db.UserLanguages.AnyAsync(x => x.LanguageId == id)
                    || await _db.Posts.AnyAsync(p => p.LanguageId == id);

        if (inUse)
        {
            TempData["Error"] = $"\"{language.Name}\" is used by courses, learners or posts, so it cannot be deleted. Deactivate it instead.";
            return RedirectToAction(nameof(Index));
        }

        _db.Languages.Remove(language);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Language \"{language.Name}\" was deleted.";
        return RedirectToAction(nameof(Index));
    }
}
