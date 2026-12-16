using GameShopApi.DTOs;
using GameShopApi.Models;
using GameShopApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameShopApi.Controllers;

/// <summary>Quản lý vật phẩm – chỉ Admin.</summary>
[ApiController]
[Route("api/admin/items")]
[Produces("application/json")]
[Authorize(Roles = AppRoles.Admin)]
public class AdminItemsController(AdminService adminService) : AppControllerBase
{
    /// <summary>Mọi vật phẩm (kể cả ngừng bán, kèm IsActive), tìm theo tên.</summary>
    [HttpGet]
    [ProducesResponseType<List<AdminItemResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] string? name) =>
        FromResult(await adminService.GetItemsAsync(name));

    /// <summary>Thêm vật phẩm mới (IsActive = true).</summary>
    [HttpPost]
    [ProducesResponseType<AdminItemResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateItemRequest request) =>
        FromResult(await adminService.CreateItemAsync(request));

    /// <summary>Chỉ cập nhật Price, Stock, IsActive (không sửa ItemName, Type).</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType<AdminItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, UpdateItemRequest request) =>
        FromResult(await adminService.UpdateItemAsync(id, request));

    /// <summary>Chỉ xóa được khi vật phẩm chưa có lịch sử mua và không ai đang giữ.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id) =>
        FromResult(await adminService.DeleteItemAsync(id));
}
