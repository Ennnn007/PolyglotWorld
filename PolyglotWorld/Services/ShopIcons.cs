using PolyglotWorld.Models;

namespace PolyglotWorld.Services;

public static class ShopIcons
{
    public static string Emoji(ShopItemType type) => type switch
    {
        ShopItemType.StreakFreeze => "❄️",
        ShopItemType.ExtraHeart => "❤️",
        ShopItemType.XpBooster => "⚡",
        ShopItemType.Badge => "🏅",
        ShopItemType.ProfileDecoration => "🖼️",
        _ => "🎁"
    };

    public static string Label(ShopItemType type) => type switch
    {
        ShopItemType.StreakFreeze => "Streak Freeze",
        ShopItemType.ExtraHeart => "Extra Heart",
        ShopItemType.XpBooster => "XP Booster",
        ShopItemType.Badge => "Badge",
        ShopItemType.ProfileDecoration => "Profile decoration",
        _ => type.ToString()
    };
}