using System.ComponentModel.DataAnnotations;

namespace GameShopApi.DTOs;

public class BuyRequest
{
    /// <example>8</example>
    [Range(1, int.MaxValue, ErrorMessage = "ItemId không hợp lệ.")]
    public int ItemId { get; set; }

    /// <summary>Từ 1 đến 99.</summary>
    /// <example>2</example>
    [Range(1, 99, ErrorMessage = "Quantity phải từ 1 đến 99.")]
    public int Quantity { get; set; }
}

public class SellRequest
{
    /// <example>4</example>
    [Range(1, int.MaxValue, ErrorMessage = "ItemId không hợp lệ.")]
    public int ItemId { get; set; }

    /// <summary>Lớn hơn 0 và không vượt quá số đang có trong kho.</summary>
    /// <example>2</example>
    [Range(1, int.MaxValue, ErrorMessage = "Quantity phải lớn hơn 0.")]
    public int Quantity { get; set; }
}

public record ShopItemResponse(int ItemId, string ItemName, string Type, int Price, int Stock);

public record BuyResponse(int ItemId, string ItemName, int BoughtQuantity, int TotalPrice, int Gold, int Quantity);

public record InventoryItemResponse(int ItemId, string ItemName, string Type, int Quantity);

public record SellResponse(int ItemId, string ItemName, int SoldQuantity, int GoldReceived, int Gold, int Quantity);

public record PurchaseHistoryResponse(string ItemName, int Quantity, int UnitPrice, int TotalPrice, DateTime CreatedAt);
