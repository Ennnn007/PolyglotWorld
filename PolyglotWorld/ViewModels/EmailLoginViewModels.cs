using System.ComponentModel.DataAnnotations;

namespace PolyglotWorld.ViewModels;

public class EmailLoginViewModel
{
    [Required(ErrorMessage = "Please enter your email.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    /// <summary>learner, educator or admin - which login page the person came from</summary>
    public string Role { get; set; } = "learner";
}

public class EmailLoginVerifyViewModel
{
    [Required]
    public string Email { get; set; } = string.Empty;

    public string Role { get; set; } = "learner";

    [Required(ErrorMessage = "Please enter the 6-digit code.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "The code has 6 digits.")]
    [Display(Name = "6-digit code")]
    public string Code { get; set; } = string.Empty;
}
