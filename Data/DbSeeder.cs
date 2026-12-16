using GameShopApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GameShopApi.Data;

/// <summary>Chạy lúc khởi động: tự áp Migration rồi tạo dữ liệu mẫu nếu bảng Player còn trống.</summary>
public static class DbSeeder
{
    public const string DefaultPassword = "Abc@123";

    public static async Task MigrateAndSeedAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (!db.Database.GetMigrations().Any())
            throw new InvalidOperationException("Project chưa có Migration. Chạy: dotnet ef migrations add InitialCreate");

        await db.Database.MigrateAsync();

        if (await db.Players.AnyAsync())
            return;

        var hasher = new PasswordHasher<Player>();
        Player CreateAccount(string username, string displayName, string role, int gold)
        {
            var player = new Player
            {
                Username = username,
                DisplayName = displayName,
                Role = role,
                Gold = gold,
                IsLocked = false,
                TokenVersion = 0
            };
            player.PasswordHash = hasher.HashPassword(player, DefaultPassword);
            return player;
        }

        // 1 Admin + 5 người chơi, mật khẩu mặc định Abc@123, mỗi người chơi 1000 Gold.
        var admin = CreateAccount("admin", "Quản trị viên", AppRoles.Admin, 0);
        var player1 = CreateAccount("player01", "Nguyễn Văn An", AppRoles.Player, 1000);
        var player2 = CreateAccount("player02", "Trần Thị Bình", AppRoles.Player, 1000);
        var player3 = CreateAccount("player03", "Lê Hoàng Cường", AppRoles.Player, 1000);
        var player4 = CreateAccount("player04", "Phạm Minh Dũng", AppRoles.Player, 1000);
        var player5 = CreateAccount("player05", "Võ Thị Em", AppRoles.Player, 1000);

        // 8 vật phẩm đủ 3 loại; Cung Cổ ngừng bán, Khiên Rồng hết hàng, Giáp Sắt chỉ còn 2.
        var woodenSword = new Item { ItemName = "Kiếm Gỗ", Type = ItemTypes.Weapon, Price = 200, Stock = 47, IsActive = true };
        var ironSword = new Item { ItemName = "Kiếm Sắt", Type = ItemTypes.Weapon, Price = 400, Stock = 20, IsActive = true };
        var ancientBow = new Item { ItemName = "Cung Cổ", Type = ItemTypes.Weapon, Price = 300, Stock = 10, IsActive = false };
        var leatherArmor = new Item { ItemName = "Giáp Da", Type = ItemTypes.Armor, Price = 151, Stock = 28, IsActive = true };
        var ironArmor = new Item { ItemName = "Giáp Sắt", Type = ItemTypes.Armor, Price = 600, Stock = 2, IsActive = true };
        var dragonShield = new Item { ItemName = "Khiên Rồng", Type = ItemTypes.Armor, Price = 900, Stock = 0, IsActive = true };
        var healthPotion = new Item { ItemName = "Bình Máu Nhỏ", Type = ItemTypes.Potion, Price = 50, Stock = 95, IsActive = true };
        var manaPotion = new Item { ItemName = "Bình Mana", Type = ItemTypes.Potion, Price = 80, Stock = 100, IsActive = true };

        // Lưu tài khoản và vật phẩm trước để có Id, rồi mới tạo kho đồ / lịch sử mua – cả hai lần lưu chung một transaction.
        await using var transaction = await db.Database.BeginTransactionAsync();

        db.Players.AddRange(admin, player1, player2, player3, player4, player5);
        db.Items.AddRange(woodenSword, ironSword, ancientBow, leatherArmor, ironArmor, dragonShield, healthPotion, manaPotion);
        await db.SaveChangesAsync();

        // 2 người chơi có sẵn đồ trong kho, lịch sử mua khớp với kho.
        var now = DateTime.UtcNow;
        db.Inventories.AddRange(
            new Inventory { PlayerId = player1.PlayerId, ItemId = woodenSword.ItemId, Quantity = 2 },
            new Inventory { PlayerId = player1.PlayerId, ItemId = healthPotion.ItemId, Quantity = 5 },
            new Inventory { PlayerId = player2.PlayerId, ItemId = leatherArmor.ItemId, Quantity = 2 },
            new Inventory { PlayerId = player2.PlayerId, ItemId = woodenSword.ItemId, Quantity = 1 });

        db.Purchases.AddRange(
            new Purchase { PlayerId = player1.PlayerId, ItemId = woodenSword.ItemId, Quantity = 2, UnitPrice = 200, TotalPrice = 400, CreatedAt = now.AddDays(-3) },
            new Purchase { PlayerId = player1.PlayerId, ItemId = healthPotion.ItemId, Quantity = 5, UnitPrice = 50, TotalPrice = 250, CreatedAt = now.AddDays(-2) },
            new Purchase { PlayerId = player2.PlayerId, ItemId = leatherArmor.ItemId, Quantity = 2, UnitPrice = 151, TotalPrice = 302, CreatedAt = now.AddDays(-2).AddHours(1) },
            new Purchase { PlayerId = player2.PlayerId, ItemId = woodenSword.ItemId, Quantity = 1, UnitPrice = 200, TotalPrice = 200, CreatedAt = now.AddDays(-1) });

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
