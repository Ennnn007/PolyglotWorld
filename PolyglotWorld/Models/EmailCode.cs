using System.ComponentModel.DataAnnotations;

namespace PolyglotWorld.Models;

public enum EmailCodePurpose { VerifyEmail = 0, ResetPassword = 1, Login = 2, Payment = 3 }

/// <summary>A 6-digit code sent by email (to verify an email address or to reset a password). Only a hash of the code is stored.</summary>
public class EmailCode
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    public EmailCodePurpose Purpose { get; set; }

    [Required]
    public string CodeHash { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }
    public int FailedAttempts { get; set; }
    public DateTime? UsedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
