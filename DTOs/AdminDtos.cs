using System.ComponentModel.DataAnnotations;

namespace GameShopApi.DTOs;

public class CreateItemRequest
{
    /// <summary>Bắt buộc, tối đa 50 ký tự, không trùng (không phân biệt hoa thường).</summary>
    /// <example>Rìu Chiến</example>
    [Required(ErrorMessage = "ItemName là bắt buộc.")]
    [MaxLength(50, ErrorMessage = "ItemName tối đa 50 ký tự.")]
    public string ItemName { get; set; } = string.Empty;

    /// <summary>Weapon, Armor hoặc Potion.</summary>
    /// <example>Weapon</example>
    [Required(ErrorMessage = "Type là bắt buộc.")]
    public string Type { get; set; } = string.Empty;

    /// <summary>Từ 1 đến 100000.</summary>
    /// <example>350</example>
    [Required(ErrorMessage = "Price là bắt buộc.")]
    [Range(1, 100000, ErrorMessage = "Price phải từ 1 đến 100000.")]
    public int? Price { get; set; }

    /// <summary>Từ 0 trở lên.</summary>
    /// <example>10</example>
    [Required(ErrorMessage = "Stock là bắt buộc.")]
    [Range(0, int.MaxValue, ErrorMessage = "Stock phải từ 0 trở lên.")]
    public int? Stock { get; set; }
}

/// <summary>Chỉ sửa Price, Stock, IsActive. Không có ItemName và Type nên không sửa được hai cột này.</summary>
public class UpdateItemRequest
{
    /// <summary>Từ 1 đến 100000.</summary>
    /// <example>300</example>
    [Required(ErrorMessage = "Price là bắt buộc.")]
    [Range(1, 100000, ErrorMessage = "Price phải từ 1 đến 100000.")]
    public int? Price { get; set; }

    /// <summary>Từ 0 trở lên.</summary>
    /// <example>50</example>
    [Required(ErrorMessage = "Stock là bắt buộc.")]
    [Range(0, int.MaxValue, ErrorMessage = "Stock phải từ 0 trở lên.")]
    public int? Stock { get; set; }

    /// <summary>true = đang bán, false = ngừng bán.</summary>
    /// <example>true</example>
    [Required(ErrorMessage = "IsActive là bắt buộc (true hoặc false).")]
    public bool? IsActive { get; set; }
}

public record AdminItemResponse(int ItemId, string ItemName, string Type, int Price, int Stock, bool IsActive);

public record AdminPlayerResponse(int PlayerId, string Username, string DisplayName, int Gold, bool IsLocked);
