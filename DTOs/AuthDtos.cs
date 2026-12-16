using System.ComponentModel.DataAnnotations;

namespace GameShopApi.DTOs;

public class RegisterRequest
{
    /// <summary>4–20 ký tự, chỉ chữ cái không dấu và chữ số; không trùng (không phân biệt hoa thường).</summary>
    /// <example>player06</example>
    [Required(ErrorMessage = "Username là bắt buộc.")]
    [RegularExpression("^[A-Za-z0-9]{4,20}$", ErrorMessage = "Username phải dài 4–20 ký tự, chỉ gồm chữ cái không dấu và chữ số.")]
    public string Username { get; set; } = string.Empty;

    /// <summary>Tối thiểu 6 ký tự.</summary>
    /// <example>Abc@123</example>
    [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
    [MinLength(6, ErrorMessage = "Mật khẩu phải có tối thiểu 6 ký tự.")]
    public string Password { get; set; } = string.Empty;

    /// <summary>Bắt buộc, tối đa 50 ký tự.</summary>
    /// <example>Người chơi mới</example>
    [Required(ErrorMessage = "DisplayName là bắt buộc.")]
    [MaxLength(50, ErrorMessage = "DisplayName tối đa 50 ký tự.")]
    public string DisplayName { get; set; } = string.Empty;
}

public class LoginRequest
{
    /// <example>player01</example>
    [Required(ErrorMessage = "Username là bắt buộc.")]
    public string Username { get; set; } = string.Empty;

    /// <example>Abc@123</example>
    [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
    public string Password { get; set; } = string.Empty;
}

public class ChangePasswordRequest
{
    /// <example>Abc@123</example>
    [Required(ErrorMessage = "Mật khẩu hiện tại là bắt buộc.")]
    public string CurrentPassword { get; set; } = string.Empty;

    /// <summary>Tối thiểu 6 ký tự, khác mật khẩu hiện tại.</summary>
    /// <example>Abc@456</example>
    [Required(ErrorMessage = "Mật khẩu mới là bắt buộc.")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới phải có tối thiểu 6 ký tự.")]
    public string NewPassword { get; set; } = string.Empty;
}

public record RegisterResponse(int PlayerId, string Username, string DisplayName, int Gold, string Role);

/// <summary>Kết quả đăng nhập trả cho client: KHÔNG có token (token nằm trong cookie HttpOnly).</summary>
public record LoginResponse(string Message, string Username, string DisplayName, string Role);

public record ProfileResponse(string Username, string DisplayName, int Gold, string Role, int TotalQuantity);
