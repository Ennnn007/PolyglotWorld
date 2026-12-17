using System.ComponentModel.DataAnnotations;

namespace PolyglotWorld.ViewModels;

public class VerifyEmailViewModel
{
    [Required]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the 6-digit code.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "The code has 6 digits.")]
    [Display(Name = "6-digit code")]
    public string Code { get; set; } = string.Empty;
}

public class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "Please enter your email.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordViewModel
{
    [Required]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the 6-digit code.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "The code has 6 digits.")]
    [Display(Name = "6-digit code")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a new password.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "Password must contain at least one letter and one number.")]
    [DataType(DataType.Password)]
    [Display(Name = "New password")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your new password.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm new password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class DeleteAccountViewModel
{
    [Required(ErrorMessage = "Please enter your password.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [MustBeTrue(ErrorMessage = "Please tick the box to confirm.")]
    [Display(Name = "I understand that this cannot be undone")]
    public bool Confirm { get; set; }
}

/// <summary>A checkbox that must be ticked. Checked on the server only
/// (Range(typeof(bool)) makes jQuery Validate block the form even when the box is ticked).</summary>
[AttributeUsage(AttributeTargets.Property)]
public class MustBeTrueAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is bool b && b;
}
