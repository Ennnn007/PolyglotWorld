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
public class ProfileController : Controller
{
    private static readonly string[] Genders = { "Male", "Female", "Prefer not to say" };

    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public ProfileController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    private int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    private Task<Models.User?> LoadMeAsync() => _db.Users.FirstOrDefaultAsync(u => u.Id == CurrentUserId);

    // ---------------- my profile ----------------
    public async Task<IActionResult> Index()
    {
        var me = await LoadMeAsync();
        if (me == null) return Forbid();
        return View(await BuildAsync(me, isOwner: true));
    }

    // ---------------- somebody else's public profile ----------------
    public async Task<IActionResult> Details(int id)
    {
        if (id == CurrentUserId) return RedirectToAction(nameof(Index));

        var other = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && !u.IsBlocked);
        if (other == null) return NotFound();
        return View("Index", await BuildAsync(other, isOwner: false));
    }

    // ---------------- edit profile ----------------
    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        var me = await LoadMeAsync();
        if (me == null) return Forbid();

        return View(new EditProfileViewModel
        {
            Username = me.Username,
            Bio = me.Bio,
            Country = me.Country,
            Birthday = me.Birthday,
            Gender = me.Gender,
            CurrentPicturePath = me.ProfilePicturePath
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditProfileViewModel vm)
    {
        var me = await LoadMeAsync();
        if (me == null) return Forbid();

        vm.CurrentPicturePath = me.ProfilePicturePath;
        var username = vm.Username?.Trim() ?? "";

        if (ModelState.IsValid)
        {
            if (await _db.Users.AnyAsync(u => u.Username == username && u.Id != me.Id))
                ModelState.AddModelError(nameof(vm.Username), "This username is already taken.");

            if (vm.Birthday.HasValue && (vm.Birthday.Value.Date > DateTime.Today || vm.Birthday.Value.Year < 1900))
                ModelState.AddModelError(nameof(vm.Birthday), "Please enter a real birthday.");

            if (!string.IsNullOrEmpty(vm.Gender) && !Genders.Contains(vm.Gender))
                ModelState.AddModelError(nameof(vm.Gender), "Please choose one of the options.");

            if (vm.ProfilePicture != null)
            {
                var problem = await ImageStorage.ValidateAsync(vm.ProfilePicture);
                if (problem != null) ModelState.AddModelError(nameof(vm.ProfilePicture), problem);
            }
        }

        if (!ModelState.IsValid) return View(vm);

        me.Username = username;
        me.Bio = Clean(vm.Bio);
        me.Country = Clean(vm.Country);
        me.Birthday = vm.Birthday;
        me.Gender = Clean(vm.Gender);

        if (vm.ProfilePicture != null)
        {
            ImageStorage.DeleteAvatar(me.ProfilePicturePath, _env.WebRootPath);
            me.ProfilePicturePath = await ImageStorage.SaveAvatarAsync(vm.ProfilePicture, _env.WebRootPath);
        }
        else if (vm.RemovePicture)
        {
            ImageStorage.DeleteAvatar(me.ProfilePicturePath, _env.WebRootPath);
            me.ProfilePicturePath = null;
        }

        await _db.SaveChangesAsync();
        await RefreshSignInAsync(me);   // the name in the top menu may have changed

        TempData["Success"] = "Your profile was updated.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- change password ----------------
    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var me = await LoadMeAsync();
        if (me == null) return Forbid();

        if (!PasswordHasher.Verify(vm.CurrentPassword, me.PasswordHash))
        {
            ModelState.AddModelError(nameof(vm.CurrentPassword), "Your current password is incorrect.");
            return View(vm);
        }
        if (vm.CurrentPassword == vm.NewPassword)
        {
            ModelState.AddModelError(nameof(vm.NewPassword), "Your new password must be different from the current one.");
            return View(vm);
        }

        me.PasswordHash = PasswordHasher.Hash(vm.NewPassword);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Your password was changed.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- helpers ----------------
    private async Task<ProfileViewModel> BuildAsync(Models.User user, bool isOwner)
    {
        var vm = new ProfileViewModel
        {
            Profile = user,
            IsOwner = isOwner,
            Languages = await _db.UserLanguages.Include(x => x.Language).Where(x => x.UserId == user.Id).ToListAsync(),
            Items = await _db.UserItems.Include(x => x.ShopItem).Where(x => x.UserId == user.Id && x.Quantity > 0).ToListAsync()
        };

        if (user.Role == UserRole.Learner)
            vm.Rank = await _db.Users.NotDeleted().CountAsync(u => u.Role == UserRole.Learner && u.Xp > user.Xp) + 1;

        // friend button: only between two learners
        if (!isOwner && User.IsInRole("Learner") && user.Role == UserRole.Learner)
        {
            var me = CurrentUserId;
            var f = await _db.Friendships.FirstOrDefaultAsync(x =>
                (x.RequesterId == me && x.ReceiverId == user.Id) || (x.RequesterId == user.Id && x.ReceiverId == me));

            vm.FriendshipId = f?.Id;
            vm.FriendState =
                f == null ? "none" :
                f.Status == FriendStatus.Accepted ? "friends" :
                f.Status == FriendStatus.Pending ? (f.RequesterId == me ? "sent" : "received") :
                (f.RequesterId == me ? "declined" : "none");
        }

        return vm;
    }

    private async Task RefreshSignInAsync(Models.User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role.ToString())
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        var current = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            current?.Properties ?? new AuthenticationProperties());
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
