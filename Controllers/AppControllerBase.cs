using System.Security.Claims;
using GameShopApi.DTOs;
using GameShopApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameShopApi.Controllers;

public abstract class AppControllerBase : ControllerBase
{
    /// <summary>Id người đang đăng nhập, luôn lấy từ token – không nhận từ request.</summary>
    protected int CurrentPlayerId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    /// <summary>Thành công → trả DTO với mã 2xx; thất bại → {"message": "..."} với mã lỗi tương ứng.</summary>
    protected IActionResult FromResult<T>(ServiceResult<T> result)
    {
        if (result.Succeeded)
            return StatusCode(result.StatusCode, result.Data);

        return StatusCode(result.StatusCode, new MessageResponse(result.Message));
    }
}
