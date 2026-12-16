namespace GameShopApi.DTOs;

/// <summary>Dạng chung của mọi lỗi (và các thông báo thành công không cần dữ liệu): {"message": "..."}.</summary>
public record MessageResponse(string Message);
