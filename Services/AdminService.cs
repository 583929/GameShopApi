using GameShopApi.Data;
using GameShopApi.DTOs;
using GameShopApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GameShopApi.Services;

/// <summary>Chức năng của Admin. Quyền Admin được kiểm bằng [Authorize(Roles)] ở controller, không kiểm bằng if ở đây.</summary>
public sealed class AdminService(AppDbContext db)
{
    public async Task<ServiceResult<List<AdminItemResponse>>> GetItemsAsync(string? name)
    {
        var query = db.Items.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(name))
        {
            var keyword = name.Trim().ToLowerInvariant();
            query = query.Where(item => item.ItemName.ToLower().Contains(keyword));
        }

        var items = await query
            .OrderBy(item => item.ItemId)
            .Select(item => new AdminItemResponse(item.ItemId, item.ItemName, item.Type, item.Price, item.Stock, item.IsActive))
            .ToListAsync();

        return ServiceResult<List<AdminItemResponse>>.Ok(items);
    }

    public async Task<ServiceResult<AdminItemResponse>> CreateItemAsync(CreateItemRequest request)
    {
        var itemName = request.ItemName.Trim();
        var type = ItemTypes.Normalize(request.Type);
        if (type is null)
            return ServiceResult<AdminItemResponse>.Fail(StatusCodes.Status400BadRequest, ItemTypes.InvalidMessage);

        var nameLower = itemName.ToLowerInvariant();
        if (await db.Items.AnyAsync(item => item.ItemName.ToLower() == nameLower))
            return ServiceResult<AdminItemResponse>.Fail(StatusCodes.Status409Conflict, "Tên vật phẩm đã tồn tại.");

        var newItem = new Item
        {
            ItemName = itemName,
            Type = type,
            Price = request.Price!.Value,
            Stock = request.Stock!.Value,
            IsActive = true
        };
        db.Items.Add(newItem);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return ServiceResult<AdminItemResponse>.Fail(StatusCodes.Status409Conflict, "Tên vật phẩm đã tồn tại.");
        }

        return ServiceResult<AdminItemResponse>.Ok(ToResponse(newItem), StatusCodes.Status201Created);
    }

    /// <summary>Chỉ đổi Price, Stock, IsActive. Lịch sử mua lưu UnitPrice riêng nên đổi Price không ảnh hưởng lịch sử.</summary>
    public async Task<ServiceResult<AdminItemResponse>> UpdateItemAsync(int itemId, UpdateItemRequest request)
    {
        var item = await db.Items.FirstOrDefaultAsync(entity => entity.ItemId == itemId);
        if (item is null)
            return ServiceResult<AdminItemResponse>.Fail(StatusCodes.Status404NotFound, "Vật phẩm không tồn tại.");

        item.Price = request.Price!.Value;
        item.Stock = request.Stock!.Value;
        item.IsActive = request.IsActive!.Value;
        await db.SaveChangesAsync();

        return ServiceResult<AdminItemResponse>.Ok(ToResponse(item));
    }

    public async Task<ServiceResult<MessageResponse>> DeleteItemAsync(int itemId)
    {
        var item = await db.Items.FirstOrDefaultAsync(entity => entity.ItemId == itemId);
        if (item is null)
            return ServiceResult<MessageResponse>.Fail(StatusCodes.Status404NotFound, "Vật phẩm không tồn tại.");

        var hasPurchases = await db.Purchases.AnyAsync(purchase => purchase.ItemId == itemId);
        var isOwned = await db.Inventories.AnyAsync(inventory => inventory.ItemId == itemId);
        if (hasPurchases || isOwned)
        {
            return ServiceResult<MessageResponse>.Fail(
                StatusCodes.Status409Conflict,
                "Không thể xóa vật phẩm đã có lịch sử mua hoặc đang có người chơi giữ.");
        }

        db.Items.Remove(item);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Có người vừa mua đúng lúc xóa: khóa ngoại Restrict chặn lại, vật phẩm giữ nguyên.
            return ServiceResult<MessageResponse>.Fail(
                StatusCodes.Status409Conflict,
                "Không thể xóa vật phẩm đã có lịch sử mua hoặc đang có người chơi giữ.");
        }

        return ServiceResult<MessageResponse>.Ok(new MessageResponse("Đã xóa vật phẩm."));
    }

    public async Task<ServiceResult<List<AdminPlayerResponse>>> GetPlayersAsync(string? username)
    {
        var query = db.Players.AsNoTracking().Where(player => player.Role == AppRoles.Player);

        if (!string.IsNullOrWhiteSpace(username))
        {
            var keyword = username.Trim().ToLowerInvariant();
            query = query.Where(player => player.Username.ToLower().Contains(keyword));
        }

        var players = await query
            .OrderBy(player => player.PlayerId)
            .Select(player => new AdminPlayerResponse(player.PlayerId, player.Username, player.DisplayName, player.Gold, player.IsLocked))
            .ToListAsync();

        return ServiceResult<List<AdminPlayerResponse>>.Ok(players);
    }

    /// <summary>
    /// Khóa / mở khóa người chơi. Chỉ tìm trong tài khoản người chơi (Role = Player) nên tài khoản Admin
    /// không bao giờ bị khóa. Người bị khóa bị chặn ở mọi API ngay lần gọi tiếp theo vì mỗi request đều
    /// đọc lại IsLocked từ CSDL (Program.cs → OnTokenValidated).
    /// </summary>
    public async Task<ServiceResult<AdminPlayerResponse>> SetLockAsync(int playerId, bool isLocked)
    {
        var player = await db.Players
            .FirstOrDefaultAsync(entity => entity.PlayerId == playerId && entity.Role == AppRoles.Player);

        if (player is null)
        {
            // Có tài khoản với Id này nhưng không phải người chơi → đó là tài khoản Admin.
            var accountExists = await db.Players.AnyAsync(entity => entity.PlayerId == playerId);
            return accountExists
                ? ServiceResult<AdminPlayerResponse>.Fail(StatusCodes.Status400BadRequest, "Không thể khóa hoặc mở khóa tài khoản Admin.")
                : ServiceResult<AdminPlayerResponse>.Fail(StatusCodes.Status404NotFound, "Không tìm thấy người chơi.");
        }

        player.IsLocked = isLocked;
        if (isLocked)
            player.TokenVersion++; // khóa thì thu hồi luôn mọi token đang có: mở khóa xong phải đăng nhập lại
        await db.SaveChangesAsync();

        return ServiceResult<AdminPlayerResponse>.Ok(
            new AdminPlayerResponse(player.PlayerId, player.Username, player.DisplayName, player.Gold, player.IsLocked));
    }

    private static AdminItemResponse ToResponse(Item item) =>
        new(item.ItemId, item.ItemName, item.Type, item.Price, item.Stock, item.IsActive);
}
