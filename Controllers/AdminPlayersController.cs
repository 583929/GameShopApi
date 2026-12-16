using GameShopApi.DTOs;
using GameShopApi.Models;
using GameShopApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameShopApi.Controllers;

/// <summary>Quản lý người chơi – chỉ Admin.</summary>
[ApiController]
[Route("api/admin/players")]
[Produces("application/json")]
[Authorize(Roles = AppRoles.Admin)]
public class AdminPlayersController(AdminService adminService) : AppControllerBase
{
    /// <summary>Danh sách người chơi, tìm theo Username.</summary>
    [HttpGet]
    [ProducesResponseType<List<AdminPlayerResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] string? username) =>
        FromResult(await adminService.GetPlayersAsync(username));

    /// <summary>Khóa tài khoản người chơi (không khóa được Admin). Người bị khóa bị chặn ngay ở lần gọi API tiếp theo.</summary>
    [HttpPut("{id:int}/lock")]
    [ProducesResponseType<AdminPlayerResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Lock(int id) =>
        FromResult(await adminService.SetLockAsync(id, true));

    /// <summary>Mở khóa tài khoản người chơi.</summary>
    [HttpPut("{id:int}/unlock")]
    [ProducesResponseType<AdminPlayerResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Unlock(int id) =>
        FromResult(await adminService.SetLockAsync(id, false));
}
