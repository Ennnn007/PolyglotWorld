using System.ComponentModel.DataAnnotations;
using PolyglotWorld.Models;

namespace PolyglotWorld.ViewModels;

public class UsersIndexViewModel
{
    public List<User> Users { get; set; } = new();
    public string? Search { get; set; }
    public string? Role { get; set; }
    public string? Status { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int Total { get; set; }

    public int Learners { get; set; }
    public int Educators { get; set; }
    public int Admins { get; set; }
    public int Blocked { get; set; }
    public int Unverified { get; set; }
}

public class UserDetailsViewModel
{
    public User User { get; set; } = null!;
    public bool IsSelf { get; set; }
    public int Posts { get; set; }
    public int Comments { get; set; }
    public int Friends { get; set; }
    public int QuizAttempts { get; set; }
    public int ReportsAgainst { get; set; }
    public int Tickets { get; set; }
    public int CoursesMade { get; set; }
}

public class CreateUserViewModel
{
    [Required(ErrorMessage = "Please enter a username.")]
    [StringLength(30, MinimumLength = 3, ErrorMessage = "Username must be 3-30 characters.")]
    [RegularExpression(@"^[A-Za-z0-9_.]+$", ErrorMessage = "Only letters, numbers, underscore and dot are allowed.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the email.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Account type")]
    public UserRole Role { get; set; } = UserRole.Educator;

    [StringLength(60)]
    public string? Country { get; set; }

    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "Password must contain at least one letter and one number.")]
    [Display(Name = "Temporary password (optional)")]
    public string? Password { get; set; }
}
