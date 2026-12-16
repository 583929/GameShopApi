namespace GameShopApi.Models;

/// <summary>Giá trị hợp lệ của cột Item.Type.</summary>
public static class ItemTypes
{
    public const string Weapon = "Weapon";
    public const string Armor = "Armor";
    public const string Potion = "Potion";

    public const string InvalidMessage = "Type phải là Weapon, Armor hoặc Potion.";

    private static readonly string[] All = [Weapon, Armor, Potion];

    /// <summary>Trả về đúng cách viết chuẩn (Weapon/Armor/Potion), không hợp lệ thì trả về null.</summary>
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var trimmed = value.Trim();
        return All.FirstOrDefault(type => string.Equals(type, trimmed, StringComparison.OrdinalIgnoreCase));
    }
}
