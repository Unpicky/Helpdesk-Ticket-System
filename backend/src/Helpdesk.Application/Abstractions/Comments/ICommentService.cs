using Helpdesk.Application.Comments.Models;
using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Abstractions.Comments;

public interface ICommentService
{
    Task<CommentQueryResult> GetByTicketAsync(
        Guid ticketId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default);

    Task<CommentCommandResult> AddAsync(
        Guid ticketId,
        CreateCommentRequest request,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default);
}
