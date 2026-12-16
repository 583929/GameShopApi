using GameShopApi.DTOs;
using GameShopApi.Models;
using GameShopApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameShopApi.Controllers;

/// <summary>Cửa hàng – chỉ người chơi (Role = Player).</summary>
[ApiController]
[Route("api/shop")]
[Produces("application/json")]
[Authorize(Roles = AppRoles.Player)]
public class ShopController(ShopService shopService) : AppControllerBase
{
    /// <summary>Cửa hàng: chỉ vật phẩm đang bán, tìm theo tên, lọc theo Type (Weapon/Armor/Potion), Price tăng dần.</summary>
    [HttpGet("items")]
    [ProducesResponseType<List<ShopItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetItems([FromQuery] string? name, [FromQuery] string? type) =>
        FromResult(await shopService.GetShopItemsAsync(name, type));

    /// <summary>Mua vật phẩm: trừ Gold, trừ Stock, cộng kho, ghi lịch sử mua trong một transaction.</summary>
    [HttpPost("buy")]
    [ProducesResponseType<BuyResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Buy(BuyRequest request) =>
        FromResult(await shopService.BuyAsync(CurrentPlayerId, request));
}
