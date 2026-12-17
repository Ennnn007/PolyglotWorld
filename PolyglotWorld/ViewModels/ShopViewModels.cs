using System.ComponentModel.DataAnnotations;
using PolyglotWorld.Models;

namespace PolyglotWorld.ViewModels;

public class ShopItemCardViewModel
{
    public ShopItem Item { get; set; } = null!;
    public int Owned { get; set; }
    public bool CanBuy { get; set; }
    public string? Reason { get; set; }
}

public class ShopIndexViewModel
{
    public int Gems { get; set; }
    public int Hearts { get; set; }
    public bool IsVip { get; set; }
    public List<ShopItemCardViewModel> Items { get; set; } = new();
    public List<UserItem> Inventory { get; set; } = new();
}

public class ShopItemFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Please enter the item name.")]
    [StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    [Display(Name = "Item type")]
    public ShopItemType ItemType { get; set; }

    [Range(1, 100000, ErrorMessage = "Price must be between 1 and 100000 gems.")]
    [Display(Name = "Price (gems)")]
    public int GemPrice { get; set; } = 50;

    [Display(Name = "Available in the shop")]
    public bool IsActive { get; set; } = true;
}

public class ShopAdminIndexViewModel
{
    public List<ShopItem> Items { get; set; } = new();
    public Dictionary<int, int> PurchaseCounts { get; set; } = new();
    public List<Purchase> Recent { get; set; } = new();
    public int TotalGemsSpent { get; set; }
}