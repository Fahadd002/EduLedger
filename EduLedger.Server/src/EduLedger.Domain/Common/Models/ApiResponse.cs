namespace EduLedger.Domain.Common.Models;

public class ApiResponse<T>
{
    public string? Message { get; set; }
    public bool IsSuccess { get; set; }
    public int ResponseCode { get; set; }
    public object? Meta { get; set; }
    public T? Data { get; set; }

    public static ApiResponse<T> Success(T? data, string? message = null, int code = 200, object? meta = null) => new()
    {
        Message = message,
        IsSuccess = true,
        ResponseCode = code,
        Meta = meta,
        Data = data
    };

    public static ApiResponse<T> Failure(string message, int code = 400, object? meta = null) => new()
    {
        Message = message,
        IsSuccess = false,
        ResponseCode = code,
        Meta = meta,
        Data = default
    };
}
