namespace Helpdesk.Application.Comments.Models;

public sealed record CommentQueryResult(
    bool Succeeded,
    IReadOnlyCollection<CommentResponse>? Comments,
    string? ErrorCode,
    string? Error)
{
    public static CommentQueryResult Success(IReadOnlyCollection<CommentResponse> comments)
        => new(true, comments, null, null);

    public static CommentQueryResult NotFound(string message = "Ticket not found.")
        => new(false, null, CommentErrorCodes.NotFound, message);

    public static CommentQueryResult Forbidden(string message = "Operation is not allowed.")
        => new(false, null, CommentErrorCodes.Forbidden, message);
}
