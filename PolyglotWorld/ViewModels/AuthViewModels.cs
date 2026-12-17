using System.ComponentModel.DataAnnotations;
using PolyglotWorld.Models;

namespace PolyglotWorld.ViewModels;

public class RegisterViewModel
{
    [Required(ErrorMessage = "Please enter a username.")]
    [StringLength(30, MinimumLength = 3, ErrorMessage = "Username must be 3-30 characters.")]
    [RegularExpression(@"^[A-Za-z0-9_.]+$", ErrorMessage = "Only letters, numbers, underscore and dot are allowed.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your email.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a password.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "Password must contain at least one letter and one number.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your password.")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [StringLength(60)]
    public string? Country { get; set; }
}

public class LoginViewModel
{
    [Required(ErrorMessage = "Please enter your email.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your password.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }
}

public class HomeViewModel
{
    public User? CurrentUser { get; set; }
}
