namespace GameShopApi.Models;

public class Player
{
    public int PlayerId { get; set; }

    public string Username { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public int Gold { get; set; }

    public string Role { get; set; } = AppRoles.Player;

    public bool IsLocked { get; set; }

    /// <summary>
    /// Cột thêm ngoài sơ đồ, chỉ phục vụ thu hồi token (mức 4): token mang số phiên bản này,
    /// đăng xuất / đổi mật khẩu thì tăng lên 1 nên mọi token cũ bị từ chối ngay.
    /// </summary>
    public int TokenVersion { get; set; }

    public ICollection<Inventory> Inventories { get; set; } = new List<Inventory>();

    public ICollection<Purchase> Purchases { get; set; } = new List<Purchase>();
}
