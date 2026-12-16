namespace GameShopApi.Models;

/// <summary>Lịch sử mua: UnitPrice là giá tại thời điểm mua, TotalPrice = UnitPrice × Quantity.</summary>
public class Purchase
{
    public int PurchaseId { get; set; }

    public int PlayerId { get; set; }

    public int ItemId { get; set; }

    public int Quantity { get; set; }

    public int UnitPrice { get; set; }

    public int TotalPrice { get; set; }

    public DateTime CreatedAt { get; set; }

    public Player? Player { get; set; }

    public Item? Item { get; set; }
}
