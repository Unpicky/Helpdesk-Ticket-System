namespace Helpdesk.Application.AI.Models;

public sealed record AiResult<T>(
    bool Succeeded,
    T? Data,
    string? ErrorCode,
    string? Error)
{
    public static AiResult<T> Success(T data) => new(true, data, null, null);

    public static AiResult<T> NotFound(string message) =>
        new(false, default, AiErrorCodes.NotFound, message);

    public static AiResult<T> Forbidden(string message) =>
        new(false, default, AiErrorCodes.Forbidden, message);

    public static AiResult<T> Validation(string message) =>
        new(false, default, AiErrorCodes.Validation, message);
}
