namespace Vortex.Application.DTOs.Response;

public sealed class ApiResponse<T>
{
    public bool Success { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public T? Data { get; init; }
    public string? CorrelationId { get; init; }

    private ApiResponse() { }

    public static ApiResponse<T> Ok(T? data, string message = "Success") =>
        new() { Success = true, Code = "OK", Message = message, Data = data };

    public static ApiResponse<T> Fail(string code, string message) =>
        new() { Success = false, Code = code, Message = message };
}
