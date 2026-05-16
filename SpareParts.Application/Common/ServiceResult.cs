// ============================================================
// SpareParts.Application/Common/ServiceResult.cs
// Unified return wrapper — no exceptions cross layer boundaries
// ============================================================
namespace SpareParts.Application.Common;

public class ServiceResult<T>
{
    public bool Success { get; protected set; }
    public T? Data { get; protected set; }
    public string Message { get; protected set; } = string.Empty;
    public int HttpCode { get; protected set; } = 200;

    public static ServiceResult<T> Ok(T data) =>
        new() { Success = true, Data = data, HttpCode = 200 };

    public static ServiceResult<T> Created(T data) =>
        new() { Success = true, Data = data, HttpCode = 201 };

    public static ServiceResult<T> Fail(string message, int httpCode = 400) =>
        new() { Success = false, Message = message, HttpCode = httpCode };

    public static ServiceResult<T> NotFound(string message = "العنصر غير موجود") =>
        new() { Success = false, Message = message, HttpCode = 404 };

    public static ServiceResult<T> Conflict(string message) =>
        new() { Success = false, Message = message, HttpCode = 409 };
}

// Convenience non-generic version for void operations
public class ServiceResult : ServiceResult<object>
{
    public static ServiceResult OkEmpty() =>
        new() { Success = true, HttpCode = 204 };
}

