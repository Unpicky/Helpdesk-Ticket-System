using Helpdesk.Application.Abstractions.Comments;
using Helpdesk.Application.Comments.Models;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Infrastructure.Comments;

internal sealed class CommentService(HelpdeskDbContext dbContext) : ICommentService
{
    public async Task<CommentQueryResult> GetByTicketAsync(
        Guid ticketId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default)
    {
        var ticket = await dbContext.Tickets
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == ticketId, cancellationToken);

        if (ticket is null)
        {
            return CommentQueryResult.NotFound();
        }

        if (!CanReadTicket(ticket, actorId, actorRole))
        {
            return CommentQueryResult.Forbidden();
        }

        var comments = await dbContext.Comments
            .AsNoTracking()
            .Include(x => x.Author)
            .Where(x => x.TicketId == ticketId)
            .OrderBy(x => x.CreatedAt)
            .Select(x => new CommentResponse(
                x.Id,
                x.TicketId,
                x.AuthorId,
                x.Author != null ? x.Author.Email : string.Empty,
                x.Author != null ? x.Author.Role.ToString() : string.Empty,
                x.Message,
                x.CreatedAt))
            .ToListAsync(cancellationToken);

        return CommentQueryResult.Success(comments);
    }

    public async Task<CommentCommandResult> AddAsync(
        Guid ticketId,
        CreateCommentRequest request,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default)
    {
        var ticket = await dbContext.Tickets
            .SingleOrDefaultAsync(x => x.Id == ticketId, cancellationToken);

        if (ticket is null)
        {
            return CommentCommandResult.NotFound();
        }

        if (!CanReadTicket(ticket, actorId, actorRole))
        {
            return CommentCommandResult.Forbidden();
        }

        var message = request.Message.Trim();

        if (string.IsNullOrWhiteSpace(message))
        {
            return CommentCommandResult.Validation("Message is required.");
        }

        var author = await dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == actorId, cancellationToken);

        if (author is null)
        {
            return CommentCommandResult.Forbidden("Author is not found.");
        }

        var now = DateTimeOffset.UtcNow;

        var comment = new Comment
        {
            TicketId = ticketId,
            AuthorId = actorId,
            Message = message,
            CreatedAt = now
        };

        if (ticket.FirstRespondedAt is null && actorRole is UserRole.Agent or UserRole.Admin)
        {
            ticket.FirstRespondedAt = now;
        }

        ticket.UpdatedAt = now;

        dbContext.Comments.Add(comment);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new CommentResponse(
            comment.Id,
            comment.TicketId,
            comment.AuthorId,
            author.Email,
            author.Role.ToString(),
            comment.Message,
            comment.CreatedAt);

        return CommentCommandResult.Success(response);
    }

    private static bool CanReadTicket(Ticket ticket, Guid actorId, UserRole actorRole)
    {
        return actorRole switch
        {
            UserRole.Requester => ticket.RequesterId == actorId,
            UserRole.Agent => true,
            UserRole.Admin => true,
            _ => false
        };
    }
}
