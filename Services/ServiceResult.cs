namespace GameShopApi.Services;

/// <summary>Kết quả nghiệp vụ: thành công thì có Data, thất bại thì có mã HTTP và câu báo lỗi tiếng Việt.</summary>
public sealed class ServiceResult<T>
{
    public int StatusCode { get; private init; }

    public T? Data { get; private init; }

    public string Message { get; private init; } = string.Empty;

    public bool Succeeded => StatusCode is >= 200 and < 300;

    public static ServiceResult<T> Ok(T data, int statusCode = StatusCodes.Status200OK) =>
        new() { StatusCode = statusCode, Data = data };

    public static ServiceResult<T> Fail(int statusCode, string message) =>
        new() { StatusCode = statusCode, Message = message };
}
