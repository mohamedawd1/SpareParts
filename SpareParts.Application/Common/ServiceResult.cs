// ============================================================
// SpareParts.Application/Common/ServiceResult.cs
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

// Convenience non-generic version for void/empty operations
public class ServiceResult : ServiceResult<object>
{
    // Void-specific factory
    public static ServiceResult OkEmpty() =>
        new() { Success = true, HttpCode = 204 };

    // Shadow the generic factories so they return ServiceResult, not ServiceResult<object>
    public static ServiceResult Ok() =>
        new() { Success = true, HttpCode = 200 };

    public static new ServiceResult Fail(string message, int httpCode = 400) =>
        new() { Success = false, Message = message, HttpCode = httpCode };

    public static new ServiceResult NotFound(string message = "العنصر غير موجود") =>
        new() { Success = false, Message = message, HttpCode = 404 };

    public static new ServiceResult Conflict(string message) =>
        new() { Success = false, Message = message, HttpCode = 409 };
}