using GameShopApi.Data;
using GameShopApi.DTOs;
using GameShopApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GameShopApi.Services;

/// <summary>Chức năng của người chơi: cửa hàng, mua, kho đồ, bán lại, lịch sử mua. playerId luôn lấy từ token.</summary>
public sealed class ShopService(AppDbContext db)
{
    public async Task<ServiceResult<List<ShopItemResponse>>> GetShopItemsAsync(string? name, string? type)
    {
        var query = db.Items.AsNoTracking().Where(item => item.IsActive);

        if (!string.IsNullOrWhiteSpace(type))
        {
            var normalizedType = ItemTypes.Normalize(type);
            if (normalizedType is null)
                return ServiceResult<List<ShopItemResponse>>.Fail(StatusCodes.Status400BadRequest, ItemTypes.InvalidMessage);

            query = query.Where(item => item.Type == normalizedType);
        }

        if (!string.IsNullOrWhiteSpace(name))
        {
            var keyword = name.Trim().ToLowerInvariant();
            query = query.Where(item => item.ItemName.ToLower().Contains(keyword));
        }

        var items = await query
            .OrderBy(item => item.Price)
            .ThenBy(item => item.ItemId)
            .Select(item => new ShopItemResponse(item.ItemId, item.ItemName, item.Type, item.Price, item.Stock))
            .ToListAsync();

        return ServiceResult<List<ShopItemResponse>>.Ok(items);
    }

    /// <summary>
    /// Mua: trừ Gold, trừ Stock, cộng kho, ghi Purchase trong MỘT transaction. Hai câu trừ đều có điều kiện
    /// (Stock >= số lượng, Gold >= tổng tiền) nên Gold / Stock không bao giờ âm; lỗi giữa chừng thì rollback hết.
    /// </summary>
    public async Task<ServiceResult<BuyResponse>> BuyAsync(int playerId, BuyRequest request)
    {
        var quantity = request.Quantity;

        await using var transaction = await db.Database.BeginTransactionAsync();

        var item = await db.Items.AsNoTracking().FirstOrDefaultAsync(entity => entity.ItemId == request.ItemId);
        if (item is null)
            return ServiceResult<BuyResponse>.Fail(StatusCodes.Status404NotFound, "Vật phẩm không tồn tại.");

        if (!item.IsActive)
            return ServiceResult<BuyResponse>.Fail(StatusCodes.Status400BadRequest, "Vật phẩm đang ngừng bán.");

        if (item.Stock < quantity)
            return ServiceResult<BuyResponse>.Fail(StatusCodes.Status400BadRequest, $"Không đủ số lượng: vật phẩm chỉ còn {item.Stock}.");

        var totalPrice = item.Price * quantity;
        var currentGold = await db.Players
            .Where(player => player.PlayerId == playerId)
            .Select(player => player.Gold)
            .FirstAsync();
        if (currentGold < totalPrice)
            return ServiceResult<BuyResponse>.Fail(StatusCodes.Status400BadRequest, $"Không đủ Gold: cần {totalPrice}, hiện có {currentGold}.");

        var itemId = item.ItemId;
        var stockUpdated = await db.Items
            .Where(entity => entity.ItemId == itemId && entity.IsActive && entity.Stock >= quantity)
            .ExecuteUpdateAsync(setters => setters.SetProperty(entity => entity.Stock, entity => entity.Stock - quantity));
        if (stockUpdated == 0)
            return ServiceResult<BuyResponse>.Fail(StatusCodes.Status409Conflict, "Số lượng vật phẩm vừa thay đổi, vui lòng thử lại.");

        var goldUpdated = await db.Players
            .Where(player => player.PlayerId == playerId && player.Gold >= totalPrice)
            .ExecuteUpdateAsync(setters => setters.SetProperty(player => player.Gold, player => player.Gold - totalPrice));
        if (goldUpdated == 0)
            return ServiceResult<BuyResponse>.Fail(StatusCodes.Status409Conflict, "Số Gold vừa thay đổi, vui lòng thử lại.");

        // Đã có dòng kho thì cộng dồn, chưa có thì tạo mới.
        var inventoryUpdated = await db.Inventories
            .Where(inventory => inventory.PlayerId == playerId && inventory.ItemId == itemId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(inventory => inventory.Quantity, inventory => inventory.Quantity + quantity));
        if (inventoryUpdated == 0)
            db.Inventories.Add(new Inventory { PlayerId = playerId, ItemId = itemId, Quantity = quantity });

        db.Purchases.Add(new Purchase
        {
            PlayerId = playerId,
            ItemId = itemId,
            Quantity = quantity,
            UnitPrice = item.Price,
            TotalPrice = totalPrice,
            CreatedAt = DateTime.UtcNow
        });

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Hai lệnh mua cùng lúc cùng tạo dòng kho mới: khóa chính ghép chặn lại, transaction rollback toàn bộ.
            return ServiceResult<BuyResponse>.Fail(StatusCodes.Status409Conflict, "Giao dịch bị trùng, vui lòng thử lại.");
        }

        await transaction.CommitAsync();

        var goldLeft = await db.Players.AsNoTracking()
            .Where(player => player.PlayerId == playerId)
            .Select(player => player.Gold)
            .FirstAsync();
        var quantityOwned = await db.Inventories.AsNoTracking()
            .Where(inventory => inventory.PlayerId == playerId && inventory.ItemId == itemId)
            .Select(inventory => inventory.Quantity)
            .FirstAsync();

        return ServiceResult<BuyResponse>.Ok(new BuyResponse(itemId, item.ItemName, quantity, totalPrice, goldLeft, quantityOwned));
    }

    public async Task<ServiceResult<List<InventoryItemResponse>>> GetInventoryAsync(int playerId)
    {
        var items = await db.Inventories.AsNoTracking()
            .Where(inventory => inventory.PlayerId == playerId)
            .OrderBy(inventory => inventory.Item!.ItemName)
            .ThenBy(inventory => inventory.ItemId)
            .Select(inventory => new InventoryItemResponse(
                inventory.ItemId,
                inventory.Item!.ItemName,
                inventory.Item.Type,
                inventory.Quantity))
            .ToListAsync();

        return ServiceResult<List<InventoryItemResponse>>.Ok(items);
    }

    /// <summary>
    /// Bán lại: mỗi cái nhận 50% Price hiện tại (làm tròn xuống). Cộng Gold, cộng Stock, giảm kho,
    /// kho về 0 thì xóa dòng – tất cả trong MỘT transaction. Vật phẩm ngừng bán vẫn bán lại được.
    /// </summary>
    public async Task<ServiceResult<SellResponse>> SellAsync(int playerId, SellRequest request)
    {
        var quantity = request.Quantity;
        var itemId = request.ItemId;

        await using var transaction = await db.Database.BeginTransactionAsync();

        var owned = await db.Inventories.AsNoTracking()
            .Where(inventory => inventory.PlayerId == playerId && inventory.ItemId == itemId)
            .Select(inventory => new
            {
                Quantity = inventory.Quantity,
                Price = inventory.Item!.Price,
                ItemName = inventory.Item.ItemName
            })
            .FirstOrDefaultAsync();
        if (owned is null)
            return ServiceResult<SellResponse>.Fail(StatusCodes.Status404NotFound, "Bạn không có vật phẩm này trong kho.");

        if (quantity > owned.Quantity)
            return ServiceResult<SellResponse>.Fail(StatusCodes.Status400BadRequest, $"Số lượng bán vượt quá số đang có ({owned.Quantity}).");

        var goldPerItem = owned.Price / 2; // chia số nguyên = làm tròn xuống (151 → 75)
        var goldReceived = goldPerItem * quantity;

        var inventoryUpdated = await db.Inventories
            .Where(inventory => inventory.PlayerId == playerId && inventory.ItemId == itemId && inventory.Quantity >= quantity)
            .ExecuteUpdateAsync(setters => setters.SetProperty(inventory => inventory.Quantity, inventory => inventory.Quantity - quantity));
        if (inventoryUpdated == 0)
            return ServiceResult<SellResponse>.Fail(StatusCodes.Status409Conflict, "Số lượng trong kho vừa thay đổi, vui lòng thử lại.");

        await db.Inventories
            .Where(inventory => inventory.PlayerId == playerId && inventory.ItemId == itemId && inventory.Quantity == 0)
            .ExecuteDeleteAsync();

        await db.Players
            .Where(player => player.PlayerId == playerId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(player => player.Gold, player => player.Gold + goldReceived));

        await db.Items
            .Where(item => item.ItemId == itemId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Stock, item => item.Stock + quantity));

        await transaction.CommitAsync();

        var goldLeft = await db.Players.AsNoTracking()
            .Where(player => player.PlayerId == playerId)
            .Select(player => player.Gold)
            .FirstAsync();
        var quantityLeft = await db.Inventories.AsNoTracking()
            .Where(inventory => inventory.PlayerId == playerId && inventory.ItemId == itemId)
            .Select(inventory => (int?)inventory.Quantity)
            .FirstOrDefaultAsync() ?? 0;

        return ServiceResult<SellResponse>.Ok(new SellResponse(itemId, owned.ItemName, quantity, goldReceived, goldLeft, quantityLeft));
    }

    public async Task<ServiceResult<List<PurchaseHistoryResponse>>> GetPurchaseHistoryAsync(int playerId)
    {
        var rows = await db.Purchases.AsNoTracking()
            .Where(purchase => purchase.PlayerId == playerId)
            .OrderByDescending(purchase => purchase.CreatedAt)
            .ThenByDescending(purchase => purchase.PurchaseId)
            .Select(purchase => new PurchaseHistoryResponse(
                purchase.Item!.ItemName,
                purchase.Quantity,
                purchase.UnitPrice,
                purchase.TotalPrice,
                purchase.CreatedAt))
            .ToListAsync();

        // CreatedAt lưu theo giờ UTC: đánh dấu UTC để JSON có chữ Z, client tự đổi sang giờ Việt Nam.
        var history = rows
            .Select(row => row with { CreatedAt = DateTime.SpecifyKind(row.CreatedAt, DateTimeKind.Utc) })
            .ToList();

        return ServiceResult<List<PurchaseHistoryResponse>>.Ok(history);
    }
}
