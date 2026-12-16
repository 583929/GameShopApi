using GameShopApi.DTOs;
using GameShopApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameShopApi.Controllers;

/// <summary>Tài khoản: đăng ký, đăng nhập, thông tin cá nhân, đổi mật khẩu, đăng xuất.</summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController(AuthService authService) : AppControllerBase
{
    /// <summary>Đăng ký tài khoản mới (Role = Player, Gold = 1000). Không cần đăng nhập.</summary>
    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType<RegisterResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(RegisterRequest request) =>
        FromResult(await authService.RegisterAsync(request));

    /// <summary>Đăng nhập. Token JWT được ghi vào cookie HttpOnly, body không chứa token. Không cần đăng nhập.</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var result = await authService.LoginAsync(request);
        if (!result.Succeeded)
            return StatusCode(result.StatusCode, new MessageResponse(result.Message));

        var login = result.Data!;
        Response.Cookies.Append(AuthService.CookieName, login.Token, BuildCookieOptions(login.ExpiresAt));
        return Ok(login.Response);
    }

    /// <summary>Thông tin cá nhân: Username, DisplayName, Gold, Role và tổng Quantity trong kho.</summary>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType<ProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me() =>
        FromResult(await authService.GetProfileAsync(CurrentPlayerId));

    /// <summary>Đổi mật khẩu thành công thì token cũ mất hiệu lực và cookie bị xóa – cần đăng nhập lại.</summary>
    [Authorize]
    [HttpPut("change-password")]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var result = await authService.ChangePasswordAsync(CurrentPlayerId, request);
        if (result.Succeeded)
            DeleteAuthCookie();

        return FromResult(result);
    }

    /// <summary>Đăng xuất: thu hồi token ở server (TokenVersion + 1) và xóa cookie.</summary>
    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout()
    {
        var result = await authService.LogoutAsync(CurrentPlayerId);
        DeleteAuthCookie();
        return FromResult(result);
    }

    private CookieOptions BuildCookieOptions(DateTime expiresAt) => new()
    {
        HttpOnly = true,                 // JavaScript không đọc được token
        Secure = Request.IsHttps,        // chạy https thì cookie chỉ gửi qua https
        SameSite = SameSiteMode.Strict,
        Path = "/",
        Expires = expiresAt
    };

    private void DeleteAuthCookie() =>
        Response.Cookies.Delete(AuthService.CookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Strict,
            Path = "/"
        });
}
