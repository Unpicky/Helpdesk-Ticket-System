namespace Helpdesk.Application.Admin.Models;

public sealed record AdminResult<T>(
    bool Succeeded,
    T? Data,
    string? ErrorCode,
    string? Error)
{
    public static AdminResult<T> Success(T data) => new(true, data, null, null);

    public static AdminResult<T> NotFound(string message) =>
        new(false, default, AdminErrorCodes.NotFound, message);

    public static AdminResult<T> Validation(string message) =>
        new(false, default, AdminErrorCodes.Validation, message);

    public static AdminResult<T> Conflict(string message) =>
        new(false, default, AdminErrorCodes.Conflict, message);
}
