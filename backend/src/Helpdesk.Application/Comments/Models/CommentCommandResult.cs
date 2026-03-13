namespace Helpdesk.Application.Comments.Models;

public sealed record CommentCommandResult(
    bool Succeeded,
    CommentResponse? Comment,
    string? ErrorCode,
    string? Error)
{
    public static CommentCommandResult Success(CommentResponse comment)
        => new(true, comment, null, null);

    public static CommentCommandResult NotFound(string message = "Ticket not found.")
        => new(false, null, CommentErrorCodes.NotFound, message);

    public static CommentCommandResult Forbidden(string message = "Operation is not allowed.")
        => new(false, null, CommentErrorCodes.Forbidden, message);

    public static CommentCommandResult Validation(string message)
        => new(false, null, CommentErrorCodes.Validation, message);
}
