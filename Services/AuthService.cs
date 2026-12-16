using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using GameShopApi.Data;
using GameShopApi.DTOs;
using GameShopApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace GameShopApi.Services;

/// <summary>Kết quả đăng nhập dùng nội bộ: token chỉ được controller ghi vào cookie HttpOnly, không trả trong body.</summary>
public sealed record LoginResult(string Token, DateTime ExpiresAt, LoginResponse Response);

public sealed class AuthService(AppDbContext db, IConfiguration configuration)
{
    public const string CookieName = "access_token";
    public const string TokenVersionClaim = "token_version";
    public const string AccountLockedMessage = "Tài khoản đã bị khóa";

    private readonly PasswordHasher<Player> passwordHasher = new();

    public async Task<ServiceResult<RegisterResponse>> RegisterAsync(RegisterRequest request)
    {
        var username = request.Username.Trim();
        var displayName = request.DisplayName.Trim();
        var usernameLower = username.ToLowerInvariant();

        // Không trùng, không phân biệt hoa thường.
        if (await db.Players.AnyAsync(player => player.Username.ToLower() == usernameLower))
            return ServiceResult<RegisterResponse>.Fail(StatusCodes.Status409Conflict, "Username đã tồn tại.");

        var newPlayer = new Player
        {
            Username = username,
            DisplayName = displayName,
            Role = AppRoles.Player, // đăng ký luôn là Player
            Gold = 1000,
            IsLocked = false,
            TokenVersion = 0
        };
        newPlayer.PasswordHash = passwordHasher.HashPassword(newPlayer, request.Password);

        db.Players.Add(newPlayer);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Hai request đăng ký cùng tên cùng lúc: chỉ mục unique của Username chặn lại.
            return ServiceResult<RegisterResponse>.Fail(StatusCodes.Status409Conflict, "Username đã tồn tại.");
        }

        return ServiceResult<RegisterResponse>.Ok(
            new RegisterResponse(newPlayer.PlayerId, newPlayer.Username, newPlayer.DisplayName, newPlayer.Gold, newPlayer.Role),
            StatusCodes.Status201Created);
    }

    public async Task<ServiceResult<LoginResult>> LoginAsync(LoginRequest request)
    {
        var usernameLower = request.Username.Trim().ToLowerInvariant();
        var player = await db.Players.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Username.ToLower() == usernameLower);

        if (player is null ||
            passwordHasher.VerifyHashedPassword(player, player.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            return ServiceResult<LoginResult>.Fail(StatusCodes.Status401Unauthorized, "Sai tên đăng nhập hoặc mật khẩu.");
        }

        if (player.IsLocked)
            return ServiceResult<LoginResult>.Fail(StatusCodes.Status403Forbidden, AccountLockedMessage);

        var expireMinutes = configuration.GetValue("Jwt:ExpireMinutes", 120);
        var expiresAt = DateTime.UtcNow.AddMinutes(expireMinutes);
        var token = CreateToken(player, expiresAt);

        return ServiceResult<LoginResult>.Ok(new LoginResult(
            token,
            expiresAt,
            new LoginResponse("Đăng nhập thành công.", player.Username, player.DisplayName, player.Role)));
    }

    public async Task<ServiceResult<ProfileResponse>> GetProfileAsync(int playerId)
    {
        var profile = await db.Players.AsNoTracking()
            .Where(player => player.PlayerId == playerId)
            .Select(player => new ProfileResponse(
                player.Username,
                player.DisplayName,
                player.Gold,
                player.Role,
                player.Inventories.Sum(inventory => (int?)inventory.Quantity) ?? 0))
            .FirstOrDefaultAsync();

        return profile is null
            ? ServiceResult<ProfileResponse>.Fail(StatusCodes.Status404NotFound, "Không tìm thấy tài khoản.")
            : ServiceResult<ProfileResponse>.Ok(profile);
    }

    /// <summary>Đổi mật khẩu thành công thì tăng TokenVersion: token đang dùng (và mọi token cũ) mất hiệu lực ngay.</summary>
    public async Task<ServiceResult<MessageResponse>> ChangePasswordAsync(int playerId, ChangePasswordRequest request)
    {
        var player = await db.Players.FirstOrDefaultAsync(item => item.PlayerId == playerId);
        if (player is null)
            return ServiceResult<MessageResponse>.Fail(StatusCodes.Status404NotFound, "Không tìm thấy tài khoản.");

        if (passwordHasher.VerifyHashedPassword(player, player.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
            return ServiceResult<MessageResponse>.Fail(StatusCodes.Status400BadRequest, "Mật khẩu hiện tại không đúng.");

        if (request.NewPassword == request.CurrentPassword)
            return ServiceResult<MessageResponse>.Fail(StatusCodes.Status400BadRequest, "Mật khẩu mới phải khác mật khẩu cũ.");

        player.PasswordHash = passwordHasher.HashPassword(player, request.NewPassword);
        player.TokenVersion++;
        await db.SaveChangesAsync();

        return ServiceResult<MessageResponse>.Ok(new MessageResponse("Đổi mật khẩu thành công. Vui lòng đăng nhập lại."));
    }

    /// <summary>Đăng xuất: tăng TokenVersion nên token cũ bị từ chối dù còn hạn (không chỉ xóa cookie).</summary>
    public async Task<ServiceResult<MessageResponse>> LogoutAsync(int playerId)
    {
        await db.Players
            .Where(player => player.PlayerId == playerId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(player => player.TokenVersion, player => player.TokenVersion + 1));

        return ServiceResult<MessageResponse>.Ok(new MessageResponse("Đăng xuất thành công."));
    }

    private string CreateToken(Player player, DateTime expiresAt)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims:
            [
                new Claim(ClaimTypes.NameIdentifier, player.PlayerId.ToString()),
                new Claim(ClaimTypes.Name, player.Username),
                new Claim(ClaimTypes.Role, player.Role),
                new Claim(TokenVersionClaim, player.TokenVersion.ToString())
            ],
            expires: expiresAt,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
