using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;
using PolyglotWorld.Models;

namespace PolyglotWorld.Services;

public record CodeIssueResult(bool Ok, string? DemoCode, string? Error);
public record CodeCheckResult(bool Ok, string? Error);

/// <summary>Creates, sends and checks the 6-digit email codes.</summary>
public class EmailCodeService
{
    public const int ExpiryMinutes = 10;
    public const int ResendSeconds = 60;
    public const int MaxAttempts = 5;

    private readonly AppDbContext _db;
    private readonly IEmailSender _email;
    private readonly IHostEnvironment _env;

    public EmailCodeService(AppDbContext db, IEmailSender email, IHostEnvironment env)
    {
        _db = db;
        _email = email;
        _env = env;
    }

    public async Task<CodeIssueResult> IssueAsync(string email, EmailCodePurpose purpose, string subject, string intro)
    {
        email = email.Trim().ToLowerInvariant();
        var now = DateTime.UtcNow;

        // not too often
        var last = await _db.EmailCodes.Where(c => c.Email == email && c.Purpose == purpose)
            .OrderByDescending(c => c.CreatedAt).FirstOrDefaultAsync();
        if (last != null && (now - last.CreatedAt).TotalSeconds < ResendSeconds)
        {
            var wait = (int)Math.Ceiling(ResendSeconds - (now - last.CreatedAt).TotalSeconds);
            return new CodeIssueResult(false, null, $"Please wait {wait} second(s) before asking for a new code.");
        }

        // older codes stop working
        var olds = await _db.EmailCodes.Where(c => c.Email == email && c.Purpose == purpose && c.UsedAt == null).ToListAsync();
        foreach (var o in olds) o.UsedAt = now;

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var entry = new EmailCode
        {
            Email = email,
            Purpose = purpose,
            CodeHash = PasswordHasher.Hash(code),
            ExpiresAt = now.AddMinutes(ExpiryMinutes)
        };
        _db.EmailCodes.Add(entry);
        await _db.SaveChangesAsync();

        var body = $"{intro}\n\nYour code is: {code}\n\nIt expires in {ExpiryMinutes} minutes. If you did not ask for this, you can ignore this email.";
        var sent = await _email.SendAsync(email, subject, body);

        if (sent) return new CodeIssueResult(true, null, null);

        // The code is NEVER shown on the screen: it must only reach the owner of the mailbox.
        // The email did not go out, so this code is useless: remove it (this also lifts the 60-second wait).
        _db.EmailCodes.Remove(entry);
        await _db.SaveChangesAsync();

        // while you test on your own computer (Development), the real reason is shown too
        var reason = _env.IsDevelopment() && !string.IsNullOrEmpty(_email.LastError)
            ? " [Developer info: " + _email.LastError + "]"
            : "";

        return new CodeIssueResult(false, null, _email.IsConfigured
            ? "We could not send the email. Please try again later." + reason
            : "Email sending is not set up on this server yet, so no code can be sent.");
    }

    public async Task<CodeCheckResult> CheckAsync(string email, EmailCodePurpose purpose, string? code)
    {
        email = email.Trim().ToLowerInvariant();
        var now = DateTime.UtcNow;

        var entry = await _db.EmailCodes
            .Where(c => c.Email == email && c.Purpose == purpose && c.UsedAt == null && c.ExpiresAt > now)
            .OrderByDescending(c => c.CreatedAt).FirstOrDefaultAsync();

        if (entry == null)
            return new CodeCheckResult(false, "This code has expired or was not found. Please ask for a new one.");
        if (entry.FailedAttempts >= MaxAttempts)
            return new CodeCheckResult(false, "Too many wrong tries. Please ask for a new code.");

        if (string.IsNullOrWhiteSpace(code) || !PasswordHasher.Verify(code.Trim(), entry.CodeHash))
        {
            entry.FailedAttempts++;
            await _db.SaveChangesAsync();
            var left = Math.Max(0, MaxAttempts - entry.FailedAttempts);
            return new CodeCheckResult(false, $"That code is not correct. {left} attempt(s) left.");
        }

        entry.UsedAt = now;
        await _db.SaveChangesAsync();
        return new CodeCheckResult(true, null);
    }
}
