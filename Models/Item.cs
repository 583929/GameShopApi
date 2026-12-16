namespace GameShopApi.Models;

public class Item
{
    public int ItemId { get; set; }

    public string ItemName { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public int Price { get; set; }

    public int Stock { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Inventory> Inventories { get; set; } = new List<Inventory>();

    public ICollection<Purchase> Purchases { get; set; } = new List<Purchase>();
}
