namespace Helpdesk.Application.Comments.Models;

public sealed record CommentResponse(
    Guid Id,
    Guid TicketId,
    Guid AuthorId,
    string AuthorEmail,
    string AuthorRole,
    string Message,
    DateTimeOffset CreatedAt);
