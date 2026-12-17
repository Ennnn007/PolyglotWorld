using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PolyglotWorld.Models;

public enum UserRole
{
    Learner = 0,
    Educator = 1,
    Admin = 2
}

public class User
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Username { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Learner;

    /// <summary>Random 8-digit ID that users share so friends can find them (created automatically)</summary>
    [StringLength(12)]
    public string? PublicId { get; set; }

    // Profile
    [StringLength(300)]
    public string? Bio { get; set; }
    [StringLength(60)]
    public string? Country { get; set; }
    public string? ProfilePicturePath { get; set; }
    public DateTime? Birthday { get; set; }
    [StringLength(20)]
    public string? Gender { get; set; }

    // Gamification
    public int Xp { get; set; }
    public int Gems { get; set; } = 50;
    public int Hearts { get; set; } = 5;
    public int Stars { get; set; }
    public int StreakDays { get; set; }
    public DateTime? LastStudyDate { get; set; }
    public int DailyGoalMinutes { get; set; } = 30;

    // VIP
    public bool IsVip { get; set; }
    public DateTime? VipExpiry { get; set; }

    // Account state
    public bool IsEmailVerified { get; set; }
    public bool IsBlocked { get; set; }

    // Moderation: a muted user can read, but cannot post, comment or send messages
    public DateTime? MutedUntil { get; set; }
    public int BadWordStrikes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [NotMapped] public int Level => Xp / 100 + 1;
    [NotMapped] public int XpInLevel => Xp % 100;

    public ICollection<UserLanguage> Languages { get; set; } = new List<UserLanguage>();
    public ICollection<Friendship> SentRequests { get; set; } = new List<Friendship>();
    public ICollection<Friendship> ReceivedRequests { get; set; } = new List<Friendship>();
    public ICollection<UserItem> Inventory { get; set; } = new List<UserItem>();
    public ICollection<Post> Posts { get; set; } = new List<Post>();
}
