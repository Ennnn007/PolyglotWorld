using System.ComponentModel.DataAnnotations;
using PolyglotWorld.Models;

namespace PolyglotWorld.ViewModels;

public class ProfileViewModel
{
    public User Profile { get; set; } = null!;
    public bool IsOwner { get; set; }
    public int? Rank { get; set; }
    public List<UserLanguage> Languages { get; set; } = new();
    public List<UserItem> Items { get; set; } = new();

    /// <summary>On somebody else's profile: none, sent, received, friends or declined (null = not shown)</summary>
    public string? FriendState { get; set; }
    public int? FriendshipId { get; set; }

    public bool HasFrame => Items.Any(i => i.ShopItem?.ItemType == ShopItemType.ProfileDecoration);
    public List<ShopItem> Badges => Items.Where(i => i.ShopItem?.ItemType == ShopItemType.Badge).Select(i => i.ShopItem!).ToList();
    public List<ShopItem> Decorations => Items.Where(i => i.ShopItem?.ItemType == ShopItemType.ProfileDecoration).Select(i => i.ShopItem!).ToList();
    public List<UserItem> Bag => Items.Where(i => i.ShopItem?.ItemType == ShopItemType.StreakFreeze || i.ShopItem?.ItemType == ShopItemType.XpBooster).ToList();
}

public class EditProfileViewModel
{
    [Required(ErrorMessage = "Please enter a username.")]
    [StringLength(30, MinimumLength = 3, ErrorMessage = "Username must be 3-30 characters.")]
    [RegularExpression(@"^[A-Za-z0-9_.]+$", ErrorMessage = "Only letters, numbers, underscore and dot are allowed.")]
    public string Username { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Bio can be up to 300 characters.")]
    public string? Bio { get; set; }

    [StringLength(60)]
    public string? Country { get; set; }

    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    public DateTime? Birthday { get; set; }

    public string? Gender { get; set; }

    [Display(Name = "Profile picture")]
    public IFormFile? ProfilePicture { get; set; }

    [Display(Name = "Remove my current picture")]
    public bool RemovePicture { get; set; }

    // shown on the page only (loaded from the database)
    public string? CurrentPicturePath { get; set; }
}

public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Please enter your current password.")]
    [DataType(DataType.Password)]
    [Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = string.Empty;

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
