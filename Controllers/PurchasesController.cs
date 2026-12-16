using GameShopApi.DTOs;
using GameShopApi.Models;
using GameShopApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameShopApi.Controllers;

/// <summary>Lịch sử mua – chỉ người chơi (Role = Player).</summary>
[ApiController]
[Route("api/purchases")]
[Produces("application/json")]
[Authorize(Roles = AppRoles.Player)]
public class PurchasesController(ShopService shopService) : AppControllerBase
{
    /// <summary>Lịch sử mua của người đang đăng nhập, mới nhất trước.</summary>
    [HttpGet]
    [ProducesResponseType<List<PurchaseHistoryResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine() =>
        FromResult(await shopService.GetPurchaseHistoryAsync(CurrentPlayerId));
}
