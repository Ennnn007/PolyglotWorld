using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.Services;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

/// <summary>The admin manages learner, educator and admin accounts.</summary>
[Authorize(Roles = "Admin")]
public class UsersAdminController : Controller
{
    private const int PageSize = 20;

    private readonly AppDbContext _db;
    private readonly INotifier _notifier;
    private readonly IWebHostEnvironment _env;

    public UsersAdminController(AppDbContext db, INotifier notifier, IWebHostEnvironment env)
    {
        _db = db;
        _notifier = notifier;
        _env = env;
    }

    private int CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    // ---------------- list with search and filters ----------------
    public async Task<IActionResult> Index(string? q, string? role, string? status, int page = 1)
    {
        var query = _db.Users.NotDeleted();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(u => u.Username.Contains(term) || u.Email.Contains(term));
        }

        if (Enum.TryParse<UserRole>(role, true, out var parsedRole)) query = query.Where(u => u.Role == parsedRole);
        else role = null;

        switch (status)
        {
            case "active": query = query.Where(u => !u.IsBlocked && u.IsEmailVerified); break;
            case "blocked": query = query.Where(u => u.IsBlocked); break;
            case "unverified": query = query.Where(u => !u.IsEmailVerified && !u.IsBlocked); break;
            default: status = null; break;
        }

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Min(Math.Max(page, 1), totalPages);

        return View(new UsersIndexViewModel
        {
            Search = q,
            Role = role,
            Status = status,
            Page = page,
            TotalPages = totalPages,
            Total = total,
            Users = await query.OrderByDescending(u => u.CreatedAt).Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(),
            Learners = await _db.Users.NotDeleted().CountAsync(u => u.Role == UserRole.Learner),
            Educators = await _db.Users.NotDeleted().CountAsync(u => u.Role == UserRole.Educator),
            Admins = await _db.Users.NotDeleted().CountAsync(u => u.Role == UserRole.Admin),
            Blocked = await _db.Users.NotDeleted().CountAsync(u => u.IsBlocked),
            Unverified = await _db.Users.NotDeleted().CountAsync(u => !u.IsEmailVerified && !u.IsBlocked)
        });
    }

    // ---------------- one account ----------------
    public async Task<IActionResult> Details(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null || user.Email.EndsWith(UserQueryExtensions.DeletedDomain)) return NotFound();

        return View(new UserDetailsViewModel
        {
            User = user,
            IsSelf = user.Id == CurrentUserId,
            Posts = await _db.Posts.CountAsync(p => p.UserId == id),
            Comments = await _db.Comments.CountAsync(c => c.UserId == id),
            Friends = await _db.Friendships.CountAsync(f => f.Status == FriendStatus.Accepted && (f.RequesterId == id || f.ReceiverId == id)),
            QuizAttempts = await _db.QuizAttempts.CountAsync(a => a.UserId == id),
            ReportsAgainst = await _db.Reports.CountAsync(r => r.TargetUserId == id),
            Tickets = await _db.SupportTickets.CountAsync(t => t.UserId == id),
            CoursesMade = await _db.Courses.CountAsync(c => c.CreatedByUserId == id)
        });
    }

    // ---------------- create an educator / admin / learner account ----------------
    [HttpGet]
    public IActionResult Create() => View(new CreateUserViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var username = vm.Username.Trim();
        var email = vm.Email.Trim().ToLowerInvariant();

        if (await _db.Users.AnyAsync(u => u.Email == email))
            ModelState.AddModelError(nameof(vm.Email), "This email is already registered.");
        if (await _db.Users.AnyAsync(u => u.Username == username))
            ModelState.AddModelError(nameof(vm.Username), "This username is already taken.");
        if (!ModelState.IsValid) return View(vm);

        var typed = !string.IsNullOrWhiteSpace(vm.Password);
        var password = typed ? vm.Password! : GeneratePassword();

        var user = new User
        {
            Username = username,
            Email = email,
            Country = string.IsNullOrWhiteSpace(vm.Country) ? null : vm.Country.Trim(),
            Role = vm.Role,
            PasswordHash = PasswordHasher.Hash(password),
            IsEmailVerified = true      // the admin vouches for this person
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var emailed = !typed && _notifier.TemporaryPassword(user, password, newAccount: true);

        TempData["Success"] = typed
            ? $"{vm.Role} account \"{username}\" was created with the password you entered."
            : emailed
                ? $"{vm.Role} account \"{username}\" was created. The temporary password was sent to {email}."
                : $"{vm.Role} account \"{username}\" was created. Temporary password: {password}  (shown only once - the email could not be sent, so please tell the person and ask them to change it in Settings).";
        return RedirectToAction(nameof(Details), new { id = user.Id });
    }

    // ---------------- block / unblock ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetBlocked(int id, bool blocked)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();

        if (user.Id == CurrentUserId || user.Role == UserRole.Admin)
        {
            TempData["Error"] = "Administrator accounts cannot be blocked.";
            return RedirectToAction(nameof(Details), new { id });
        }

        user.IsBlocked = blocked;
        await _db.SaveChangesAsync();

        _notifier.AccountBlockedChanged(user, blocked);

        TempData["Success"] = blocked
            ? $"{user.Username} was blocked and is logged out."
            : $"{user.Username} was unblocked and can log in again.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------------- remove a bad-word mute ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Unmute(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();

        user.MutedUntil = null;
        user.BadWordStrikes = 0;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{user.Username} is no longer muted and the strikes were reset.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------------- change between learner and educator ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetRole(int id, UserRole role)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();

        if (user.Id == CurrentUserId || user.Role == UserRole.Admin || role == UserRole.Admin)
        {
            TempData["Error"] = "Administrator roles cannot be changed here.";
            return RedirectToAction(nameof(Details), new { id });
        }

        user.Role = role;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{user.Username} is now a {role}. They must log in again on the {role} login page.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------------- give a temporary password ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();

        if (user.Role == UserRole.Admin)
        {
            TempData["Error"] = "Administrators change their own password in Settings.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var password = GeneratePassword();
        user.PasswordHash = PasswordHasher.Hash(password);
        await _db.SaveChangesAsync();

        var emailed = _notifier.TemporaryPassword(user, password, newAccount: false);

        TempData["Success"] = emailed
            ? $"A new temporary password was sent to {user.Email}."
            : $"New temporary password for {user.Username}: {password}  (shown only once - the email could not be sent).";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------------- delete an account ----------------
    // Other tables point to this user (posts, messages, quiz attempts...), so the account is anonymised and
    // closed - the same way as when a person deletes their own account in Settings.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();

        if (user.Id == CurrentUserId || user.Role == UserRole.Admin)
        {
            TempData["Error"] = "Administrator accounts cannot be deleted.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var oldName = user.Username;
        var oldEmail = user.Email;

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

        var pending = await _db.Friendships
            .Where(f => (f.RequesterId == user.Id || f.ReceiverId == user.Id) && f.Status == FriendStatus.Pending).ToListAsync();
        _db.Friendships.RemoveRange(pending);
        _db.EmailCodes.RemoveRange(await _db.EmailCodes.Where(c => c.Email == oldEmail).ToListAsync());

        await _db.SaveChangesAsync();

        TempData["Success"] = $"The account of {oldName} was deleted. Their posts and messages stay but show as \"deleted_{user.Id}\".";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- mark the email as verified ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyEmail(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound();

        user.IsEmailVerified = true;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{user.Username}'s email is now marked as verified.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // 10 characters: letters and numbers (no look-alike characters like 0/O or 1/l)
    private static string GeneratePassword()
    {
        const string letters = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";

        var chars = new List<char>();
        for (var i = 0; i < 8; i++) chars.Add(letters[RandomNumberGenerator.GetInt32(letters.Length)]);
        for (var i = 0; i < 2; i++) chars.Add(digits[RandomNumberGenerator.GetInt32(digits.Length)]);

        // shuffle
        for (var i = chars.Count - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }
        return new string(chars.ToArray());
    }
}
