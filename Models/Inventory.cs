namespace GameShopApi.Models;

/// <summary>Kho đồ: khóa chính ghép (PlayerId, ItemId).</summary>
public class Inventory
{
    public int PlayerId { get; set; }

    public int ItemId { get; set; }

    public int Quantity { get; set; }

    public Player? Player { get; set; }

    public Item? Item { get; set; }
}
