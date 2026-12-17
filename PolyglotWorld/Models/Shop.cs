using System.ComponentModel.DataAnnotations;

namespace PolyglotWorld.Models;

public enum ShopItemType { StreakFreeze = 0, ExtraHeart = 1, XpBooster = 2, Badge = 3, ProfileDecoration = 4 }

public class ShopItem
{
    public int Id { get; set; }
    [Required, StringLength(80)] public string Name { get; set; } = string.Empty;
    [StringLength(300)] public string? Description { get; set; }
    public ShopItemType ItemType { get; set; }
    public int GemPrice { get; set; }
    public bool IsActive { get; set; } = true;
}

public class UserItem
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int ShopItemId { get; set; }
    public ShopItem? ShopItem { get; set; }
    public int Quantity { get; set; }
}

public class Purchase
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int ShopItemId { get; set; }
    public ShopItem? ShopItem { get; set; }
    public int GemsSpent { get; set; }
    public DateTime PurchasedAt { get; set; } = DateTime.UtcNow;
}
