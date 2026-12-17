using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;
using PolyglotWorld.Services;
using PolyglotWorld.ViewModels;

namespace PolyglotWorld.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _db;
    private readonly EmailCodeService _codes;

    public AccountController(AppDbContext db, EmailCodeService codes)
    {
        _db = db;
        _codes = codes;
    }

    // ---------- REGISTER (learners only) ----------
    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View(new RegisterViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var email = vm.Email.Trim().ToLowerInvariant();
        var username = vm.Username.Trim();

        // The account was already created but never verified (for example the first try was slow, or the
        // code email did not arrive): do not block the person with "already registered", send a new code instead.
        var waiting = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (waiting != null && !waiting.IsEmailVerified && !waiting.IsBlocked && waiting.Role == UserRole.Learner)
        {
            if (await SendVerificationCodeAsync(email))
                TempData["Success"] = "This email was registered before but not verified yet. We sent you a new 6-digit code.";
            return RedirectToAction(nameof(VerifyEmail), new { email });
        }

        if (waiting != null)
            ModelState.AddModelError(nameof(vm.Email), "This email is already registered.");
        if (await _db.Users.AnyAsync(u => u.Username == username))
            ModelState.AddModelError(nameof(vm.Username), "This username is already taken.");
        if (!ModelState.IsValid) return View(vm);

        _db.Users.Add(new User
        {
            Username = username,
            Email = email,
            PasswordHash = PasswordHasher.Hash(vm.Password),
            Country = vm.Country?.Trim(),
            Role = UserRole.Learner,     // only an admin can create educator or admin accounts
            IsEmailVerified = false      // the learner must enter the emailed code first
        });
        await _db.SaveChangesAsync();

        // say clearly that the account exists, so a slow or failed email never looks like a failed sign-up
        if (await SendVerificationCodeAsync(email))
            TempData["Success"] = $"Your account was created! We sent a 6-digit code to {email}. Enter it below to finish.";
        else
            TempData["Error"] = "Your account was created, but the code email could not be sent. "
                + (TempData.Peek("Error") as string) + " Press \"Send a new code\" to try again.";
        return RedirectToAction(nameof(VerifyEmail), new { email });
    }

    // ---------- EMAIL VERIFICATION ----------
    [HttpGet]
    public IActionResult VerifyEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return RedirectToAction(nameof(Login));
        return View(new VerifyEmailViewModel { Email = email });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyEmail(VerifyEmailViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var email = vm.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "We could not find this account. Please register again.");
            return View(vm);
        }

        if (user.IsEmailVerified)
        {
            TempData["Success"] = "Your email is already verified. Please log in.";
            return LoginPageFor(user.Role);
        }

        var check = await _codes.CheckAsync(email, EmailCodePurpose.VerifyEmail, vm.Code);
        if (!check.Ok)
        {
            ModelState.AddModelError(nameof(vm.Code), check.Error ?? "The code is not correct.");
            return View(vm);
        }

        user.IsEmailVerified = true;
        await _db.SaveChangesAsync();

        if (user.IsBlocked)
        {
            TempData["Error"] = "Your account has been blocked. Please contact customer service.";
            return LoginPageFor(user.Role);
        }

        await SignInUser(user, rememberMe: false);
        TempData["Success"] = "Your email is verified. Welcome to LinguaSphere!";
        return RedirectToAction("Index", "Home");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendCode(string? email)
    {
        email = email?.Trim().ToLowerInvariant() ?? "";
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user != null && !user.IsEmailVerified)
            await SendVerificationCodeAsync(email);
        else
            TempData["Success"] = "If this email needs verification, we sent a new code.";

        return RedirectToAction(nameof(VerifyEmail), new { email });
    }

    // ---------- FORGOT / RESET PASSWORD ----------
    [HttpGet]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var email = vm.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email && !u.IsBlocked);

        if (user != null)
        {
            var result = await _codes.IssueAsync(email, EmailCodePurpose.ResetPassword,
                "Your LinguaSphere password reset code", "We received a request to reset your LinguaSphere password.");
            if (result.DemoCode != null) TempData["DemoCode"] = result.DemoCode;
        }

        // the same answer whether or not the email exists, so nobody can test which emails are registered
        TempData["Success"] = "If this email is registered, we sent a 6-digit code to it.";
        return RedirectToAction(nameof(ResetPassword), new { email });
    }

    [HttpGet]
    public IActionResult ResetPassword(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return RedirectToAction(nameof(ForgotPassword));
        return View(new ResetPasswordViewModel { Email = email });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var email = vm.Email.Trim().ToLowerInvariant();
        var check = await _codes.CheckAsync(email, EmailCodePurpose.ResetPassword, vm.Code);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email && !u.IsBlocked);

        if (!check.Ok || user == null)
        {
            ModelState.AddModelError(nameof(vm.Code), check.Error ?? "The code is not correct.");
            return View(vm);
        }

        user.PasswordHash = PasswordHasher.Hash(vm.NewPassword);
        user.IsEmailVerified = true;     // they proved they own this email
        await _db.SaveChangesAsync();

        TempData["Success"] = "Your password was changed. Please log in.";
        return LoginPageFor(user.Role);
    }

    // ---------- LEARNER LOGIN ----------
    [HttpGet]
    public IActionResult Login(string? returnUrl = null) => LoginPage("Login", returnUrl);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Login(LoginViewModel vm, string? returnUrl = null) =>
        DoLoginAsync(vm, returnUrl, UserRole.Learner, "Login");

    // ---------- EDUCATOR (QUIZ CREATOR) LOGIN ----------
    [HttpGet]
    public IActionResult EducatorLogin(string? returnUrl = null) => LoginPage("EducatorLogin", returnUrl);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> EducatorLogin(LoginViewModel vm, string? returnUrl = null) =>
        DoLoginAsync(vm, returnUrl, UserRole.Educator, "EducatorLogin");

    // ---------- ADMIN LOGIN ----------
    [HttpGet]
    public IActionResult AdminLogin(string? returnUrl = null) => LoginPage("AdminLogin", returnUrl);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> AdminLogin(LoginViewModel vm, string? returnUrl = null) =>
        DoLoginAsync(vm, returnUrl, UserRole.Admin, "AdminLogin");

    // ---------- LOGIN WITH AN EMAIL CODE (no password) ----------
    [HttpGet]
    public IActionResult EmailLogin(string? role)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View(new EmailLoginViewModel { Role = NormaliseRole(role) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EmailLogin(EmailLoginViewModel vm)
    {
        vm.Role = NormaliseRole(vm.Role);
        if (!ModelState.IsValid) return View(vm);

        var email = vm.Email.Trim().ToLowerInvariant();
        var expected = RoleFor(vm.Role);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email && u.Role == expected && !u.IsBlocked);

        if (user != null)
        {
            var result = await _codes.IssueAsync(email, EmailCodePurpose.Login,
                "Your LinguaSphere login code", "Use this code to log in to LinguaSphere.");
            if (result.DemoCode != null) TempData["DemoCode"] = result.DemoCode;
        }

        // the same answer whether or not the email has an account
        TempData["Success"] = "If this email has an account, we sent a 6-digit code to it.";
        return RedirectToAction(nameof(EmailLoginVerify), new { email, role = vm.Role });
    }

    [HttpGet]
    public IActionResult EmailLoginVerify(string? email, string? role)
    {
        if (string.IsNullOrWhiteSpace(email)) return RedirectToAction(nameof(Login));
        return View(new EmailLoginVerifyViewModel { Email = email, Role = NormaliseRole(role) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EmailLoginVerify(EmailLoginVerifyViewModel vm)
    {
        vm.Role = NormaliseRole(vm.Role);
        if (!ModelState.IsValid) return View(vm);

        var email = vm.Email.Trim().ToLowerInvariant();
        var expected = RoleFor(vm.Role);

        var check = await _codes.CheckAsync(email, EmailCodePurpose.Login, vm.Code);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email && u.Role == expected && !u.IsBlocked);

        if (!check.Ok || user == null)
        {
            ModelState.AddModelError(nameof(vm.Code), check.Error ?? "The code is not correct.");
            return View(vm);
        }

        user.IsEmailVerified = true;     // the code proves they own this email
        await _db.SaveChangesAsync();

        await SignInUser(user, rememberMe: false);
        return RedirectToAction("Index", "Home");
    }

    private static string NormaliseRole(string? role) =>
        role?.ToLowerInvariant() switch { "admin" => "admin", "educator" => "educator", _ => "learner" };

    private static UserRole RoleFor(string role) =>
        role switch { "admin" => UserRole.Admin, "educator" => UserRole.Educator, _ => UserRole.Learner };

    // ---------- LOGOUT ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    // ---------- ACCESS DENIED ----------
    [HttpGet]
    public IActionResult AccessDenied() => View();

    // ---------- helpers ----------
    private IActionResult LoginPage(string viewName, string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        ViewData["ReturnUrl"] = returnUrl;
        return View(viewName, new LoginViewModel());
    }

    private IActionResult LoginPageFor(UserRole role) => role switch
    {
        UserRole.Admin => RedirectToAction(nameof(AdminLogin)),
        UserRole.Educator => RedirectToAction(nameof(EducatorLogin)),
        _ => RedirectToAction(nameof(Login))
    };

    // Sends the verification code. Without a mail server (demo mode) the code is shown on the next page.
    private async Task<bool> SendVerificationCodeAsync(string email)
    {
        var result = await _codes.IssueAsync(email, EmailCodePurpose.VerifyEmail,
            "Your LinguaSphere verification code", "Welcome to LinguaSphere! Use this code to verify your email address.");

        if (result.DemoCode != null) TempData["DemoCode"] = result.DemoCode;
        if (result.Error != null) TempData["Error"] = result.Error;
        else if (result.DemoCode == null) TempData["Success"] = "We sent a 6-digit code to your email.";
        return result.Error == null;
    }

    // One login routine for the three pages. Each page only accepts accounts of its own role.
    private async Task<IActionResult> DoLoginAsync(LoginViewModel vm, string? returnUrl, UserRole expectedRole, string viewName)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(viewName, vm);

        var email = vm.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user == null || !PasswordHasher.Verify(vm.Password, user.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "Incorrect email or password.");
            return View(viewName, vm);
        }

        if (user.Role != expectedRole)
        {
            ModelState.AddModelError(string.Empty, "This account cannot sign in on this page. Please use the login page for your account type.");
            return View(viewName, vm);
        }

        if (user.IsBlocked)
        {
            ModelState.AddModelError(string.Empty, "Your account has been blocked. Please contact customer service.");
            return View(viewName, vm);
        }

        if (!user.IsEmailVerified)
        {
            await SendVerificationCodeAsync(email);
            TempData["Error"] = "Please verify your email address first.";
            return RedirectToAction(nameof(VerifyEmail), new { email });
        }

        await SignInUser(user, vm.RememberMe);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    private async Task SignInUser(User user, bool rememberMe)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role.ToString())
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = rememberMe });
    }
}
