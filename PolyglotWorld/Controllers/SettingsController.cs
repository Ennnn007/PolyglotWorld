using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.Services;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

[Authorize]
public class SettingsController : Controller
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public SettingsController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    private int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public async Task<IActionResult> Index()
    {
        var user = await _db.Users.FindAsync(CurrentUserId);
        if (user == null) return Forbid();
        return View(user);
    }

    [HttpGet]
    public async Task<IActionResult> DeleteAccount()
    {
        var user = await _db.Users.FindAsync(CurrentUserId);
        if (user == null) return Forbid();
        if (user.Role == UserRole.Admin)
        {
            TempData["Error"] = "Administrator accounts cannot be deleted here.";
            return RedirectToAction(nameof(Index));
        }
        return View(new DeleteAccountViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAccount(DeleteAccountViewModel vm)
    {
        var user = await _db.Users.FindAsync(CurrentUserId);
        if (user == null) return Forbid();
        if (user.Role == UserRole.Admin) return Forbid();

        if (!ModelState.IsValid) return View(vm);

        if (!PasswordHasher.Verify(vm.Password, user.PasswordHash))
        {
            ModelState.AddModelError(nameof(vm.Password), "Incorrect password.");
            return View(vm);
        }

        var oldEmail = user.Email;

        // Other tables point to this user, so the account is anonymised and closed instead of being erased
        ImageStorage.DeleteAvatar(user.ProfilePicturePath, _env.WebRootPath);
        user.Username = $"deleted_{user.Id}";
        user.Email = $"deleted_{user.Id}@deleted.local";
        user.PasswordHash = PasswordHasher.Hash(Guid.NewGuid().ToString("N"));
        user.Bio = null;
        user.Country = null;
        user.Birthday = null;
        user.Gender = null;
        user.ProfilePicturePath = null;
        user.IsVip = false;
        user.VipExpiry = null;
        user.IsBlocked = true;

        // waiting friend requests and old email codes are not needed any more
        var pending = await _db.Friendships
            .Where(f => (f.RequesterId == user.Id || f.ReceiverId == user.Id) && f.Status == FriendStatus.Pending).ToListAsync();
        _db.Friendships.RemoveRange(pending);
        _db.EmailCodes.RemoveRange(await _db.EmailCodes.Where(c => c.Email == oldEmail).ToListAsync());

        await _db.SaveChangesAsync();
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

        TempData["Success"] = "Your account was deleted. We are sorry to see you go.";
        return RedirectToAction("Index", "Home");
    }
}
