using GameShopApi.DTOs;
using GameShopApi.Models;
using GameShopApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameShopApi.Controllers;

/// <summary>Kho đồ – chỉ người chơi (Role = Player).</summary>
[ApiController]
[Route("api/inventory")]
[Produces("application/json")]
[Authorize(Roles = AppRoles.Player)]
public class InventoryController(ShopService shopService) : AppControllerBase
{
    /// <summary>Kho đồ của người đang đăng nhập, sắp xếp theo ItemName.</summary>
    [HttpGet]
    [ProducesResponseType<List<InventoryItemResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine() =>
        FromResult(await shopService.GetInventoryAsync(CurrentPlayerId));

    /// <summary>Bán lại vật phẩm: mỗi cái nhận 50% Price hiện tại (làm tròn xuống), trong một transaction.</summary>
    [HttpPost("sell")]
    [ProducesResponseType<SellResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Sell(SellRequest request) =>
        FromResult(await shopService.SellAsync(CurrentPlayerId, request));
}
