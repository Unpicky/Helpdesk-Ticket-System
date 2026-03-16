using Helpdesk.Application.Abstractions.Tickets;
using Helpdesk.Application.Tickets.Models;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Infrastructure.Tickets;

internal sealed class TicketService(HelpdeskDbContext dbContext) : ITicketService
{
    public async Task<IReadOnlyCollection<TicketCategoryResponse>> GetCategoriesAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Categories
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new TicketCategoryResponse(x.Id, x.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<TicketSummaryResponse>> GetListAsync(
        Guid actorId,
        UserRole actorRole,
        TicketStatus? status,
        TicketPriority? priority,
        bool overdueOnly,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Tickets
            .AsNoTracking()
            .Include(x => x.Category)
            .AsQueryable();

        if (actorRole == UserRole.Requester)
        {
            query = query.Where(x => x.RequesterId == actorId);
        }

        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        if (priority.HasValue)
        {
            query = query.Where(x => x.Priority == priority.Value);
        }

        if (overdueOnly)
        {
            var now = DateTimeOffset.UtcNow;
            query = query.Where(x =>
                x.ResolutionDueAt.HasValue &&
                x.ResolutionDueAt < now &&
                x.Status != TicketStatus.Resolved &&
                x.Status != TicketStatus.Closed);
        }

        return await query
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new TicketSummaryResponse(
                x.Id,
                x.Title,
                x.CategoryId,
                x.Category != null ? x.Category.Name : string.Empty,
                x.Priority,
                x.Status,
                x.RequesterId,
                x.AssignedAgentId,
                x.CreatedAt,
                x.UpdatedAt,
                x.ResolutionDueAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<TicketCommandResult> GetByIdAsync(
        Guid ticketId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default)
    {
        var ticket = await dbContext.Tickets
            .AsNoTracking()
            .Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == ticketId, cancellationToken);

        if (ticket is null)
        {
            return TicketCommandResult.NotFound();
        }

        if (!CanRead(ticket, actorId, actorRole))
        {
            return TicketCommandResult.Forbidden();
        }

        return TicketCommandResult.Success(MapDetails(ticket));
    }

    public async Task<TicketCommandResult> CreateAsync(
        CreateTicketRequest request,
        Guid requesterId,
        CancellationToken cancellationToken = default)
    {
        var title = request.Title.Trim();
        var description = request.Description.Trim();

        if (string.IsNullOrWhiteSpace(title))
        {
            return TicketCommandResult.Validation("Title is required.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            return TicketCommandResult.Validation("Description is required.");
        }

        var category = await dbContext.Categories
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == request.CategoryId, cancellationToken);

        if (category is null)
        {
            return TicketCommandResult.Validation("Category does not exist.");
        }

        var now = DateTimeOffset.UtcNow;
        var sla = await dbContext.SlaSettings
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Priority == request.Priority, cancellationToken);

        var firstResponseDueAt = request.FirstResponseDueAt
            ?? (sla is null ? null : now.AddMinutes(sla.FirstResponseTargetMinutes));

        var resolutionDueAt = request.ResolutionDueAt
            ?? (sla is null ? null : now.AddMinutes(sla.ResolutionTargetMinutes));

        var ticket = new Ticket
        {
            Title = title,
            Description = description,
            CategoryId = category.Id,
            Priority = request.Priority,
            Status = TicketStatus.New,
            RequesterId = requesterId,
            CreatedAt = now,
            UpdatedAt = now,
            FirstResponseDueAt = firstResponseDueAt,
            ResolutionDueAt = resolutionDueAt
        };

        dbContext.Tickets.Add(ticket);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new TicketDetailsResponse(
            ticket.Id,
            ticket.Title,
            ticket.Description,
            ticket.CategoryId,
            category.Name,
            ticket.Priority,
            ticket.Status,
            ticket.RequesterId,
            ticket.AssignedAgentId,
            ticket.CreatedAt,
            ticket.UpdatedAt,
            ticket.FirstResponseDueAt,
            ticket.ResolutionDueAt,
            ticket.FirstRespondedAt,
            ticket.ResolvedAt);

        return TicketCommandResult.Success(response);
    }

    public async Task<TicketCommandResult> UpdateAsync(
        Guid ticketId,
        UpdateTicketRequest request,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default)
    {
        var ticket = await dbContext.Tickets
            .Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == ticketId, cancellationToken);

        if (ticket is null)
        {
            return TicketCommandResult.NotFound();
        }

        if (!CanUpdate(ticket, actorId, actorRole))
        {
            return TicketCommandResult.Forbidden();
        }

        if (request.Title is not null)
        {
            var title = request.Title.Trim();
            if (string.IsNullOrWhiteSpace(title))
            {
                return TicketCommandResult.Validation("Title cannot be empty.");
            }

            ticket.Title = title;
        }

        if (request.Description is not null)
        {
            var description = request.Description.Trim();
            if (string.IsNullOrWhiteSpace(description))
            {
                return TicketCommandResult.Validation("Description cannot be empty.");
            }

            ticket.Description = description;
        }

        if (request.CategoryId.HasValue)
        {
            var category = await dbContext.Categories
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == request.CategoryId.Value, cancellationToken);

            if (category is null)
            {
                return TicketCommandResult.Validation("Category does not exist.");
            }

            ticket.CategoryId = category.Id;
        }

        if (request.Priority.HasValue)
        {
            ticket.Priority = request.Priority.Value;
        }

        if (actorRole != UserRole.Requester)
        {
            if (request.FirstResponseDueAt.HasValue)
            {
                ticket.FirstResponseDueAt = request.FirstResponseDueAt;
            }

            if (request.ResolutionDueAt.HasValue)
            {
                ticket.ResolutionDueAt = request.ResolutionDueAt;
            }
        }

        ticket.UpdatedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        var refreshed = await dbContext.Tickets
            .AsNoTracking()
            .Include(x => x.Category)
            .SingleAsync(x => x.Id == ticketId, cancellationToken);

        return TicketCommandResult.Success(MapDetails(refreshed));
    }

    public async Task<TicketCommandResult> AssignAsync(
        Guid ticketId,
        AssignTicketRequest request,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default)
    {
        if (!CanAssign(actorRole))
        {
            return TicketCommandResult.Forbidden();
        }

        var ticket = await dbContext.Tickets
            .Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == ticketId, cancellationToken);

        if (ticket is null)
        {
            return TicketCommandResult.NotFound();
        }

        if (request.AssignedAgentId.HasValue)
        {
            var agent = await dbContext.Users
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == request.AssignedAgentId.Value, cancellationToken);

            if (agent is null)
            {
                return TicketCommandResult.Validation("Assigned agent does not exist.");
            }

            if (agent.Role is not (UserRole.Agent or UserRole.Admin))
            {
                return TicketCommandResult.Validation("Assigned user must have Agent or Admin role.");
            }

            ticket.AssignedAgentId = agent.Id;
        }
        else
        {
            ticket.AssignedAgentId = null;
        }

        ticket.UpdatedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        var refreshed = await dbContext.Tickets
            .AsNoTracking()
            .Include(x => x.Category)
            .SingleAsync(x => x.Id == ticketId, cancellationToken);

        return TicketCommandResult.Success(MapDetails(refreshed));
    }

    public async Task<TicketCommandResult> ChangeStatusAsync(
        Guid ticketId,
        ChangeTicketStatusRequest request,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default)
    {
        var ticket = await dbContext.Tickets
            .Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == ticketId, cancellationToken);

        if (ticket is null)
        {
            return TicketCommandResult.NotFound();
        }

        if (!CanChangeStatus(ticket, request.Status, actorId, actorRole))
        {
            return TicketCommandResult.Forbidden();
        }

        if (!IsTransitionAllowed(ticket.Status, request.Status, actorRole))
        {
            return TicketCommandResult.Validation($"Status transition from {ticket.Status} to {request.Status} is not allowed.");
        }

        var now = DateTimeOffset.UtcNow;

        if (request.Status == TicketStatus.InProgress && !ticket.FirstRespondedAt.HasValue)
        {
            ticket.FirstRespondedAt = now;
        }

        if (request.Status == TicketStatus.Resolved)
        {
            ticket.ResolvedAt = now;
        }

        ticket.Status = request.Status;
        ticket.UpdatedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        var refreshed = await dbContext.Tickets
            .AsNoTracking()
            .Include(x => x.Category)
            .SingleAsync(x => x.Id == ticketId, cancellationToken);

        return TicketCommandResult.Success(MapDetails(refreshed));
    }

    public async Task<TicketCommandResult> DeleteAsync(
        Guid ticketId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default)
    {
        var ticket = await dbContext.Tickets
            .Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == ticketId, cancellationToken);

        if (ticket is null)
        {
            return TicketCommandResult.NotFound();
        }

        if (!CanDelete(ticket, actorId, actorRole))
        {
            return TicketCommandResult.Forbidden();
        }

        var deletedSnapshot = MapDetails(ticket);

        dbContext.Tickets.Remove(ticket);
        await dbContext.SaveChangesAsync(cancellationToken);

        return TicketCommandResult.Success(deletedSnapshot);
    }

    private static bool CanRead(Ticket ticket, Guid actorId, UserRole actorRole)
    {
        return actorRole switch
        {
            UserRole.Requester => ticket.RequesterId == actorId,
            UserRole.Agent => true,
            UserRole.Admin => true,
            _ => false
        };
    }

    private static bool CanUpdate(Ticket ticket, Guid actorId, UserRole actorRole)
    {
        if (actorRole is UserRole.Agent or UserRole.Admin)
        {
            return true;
        }

        return actorRole == UserRole.Requester && ticket.RequesterId == actorId && ticket.Status == TicketStatus.New;
    }

    private static bool CanAssign(UserRole actorRole)
    {
        return actorRole is UserRole.Agent or UserRole.Admin;
    }

    private static bool CanDelete(Ticket ticket, Guid actorId, UserRole actorRole)
    {
        if (actorRole == UserRole.Admin)
        {
            return true;
        }

        return actorRole == UserRole.Requester
            && ticket.RequesterId == actorId
            && ticket.Status == TicketStatus.New;
    }

    private static bool CanChangeStatus(Ticket ticket, TicketStatus targetStatus, Guid actorId, UserRole actorRole)
    {
        if (actorRole is UserRole.Agent or UserRole.Admin)
        {
            return true;
        }

        return actorRole == UserRole.Requester
            && ticket.RequesterId == actorId
            && ticket.Status == TicketStatus.Resolved
            && targetStatus == TicketStatus.Closed;
    }

    private static bool IsTransitionAllowed(TicketStatus current, TicketStatus next, UserRole actorRole)
    {
        if (current == next)
        {
            return true;
        }

        if (actorRole == UserRole.Admin)
        {
            return true;
        }

        return current switch
        {
            TicketStatus.New => next is TicketStatus.InProgress or TicketStatus.Closed,
            TicketStatus.InProgress => next is TicketStatus.Resolved or TicketStatus.Closed,
            TicketStatus.Resolved => next is TicketStatus.Closed or TicketStatus.InProgress,
            TicketStatus.Closed => false,
            _ => false
        };
    }

    private static TicketDetailsResponse MapDetails(Ticket ticket)
    {
        return new TicketDetailsResponse(
            ticket.Id,
            ticket.Title,
            ticket.Description,
            ticket.CategoryId,
            ticket.Category?.Name ?? string.Empty,
            ticket.Priority,
            ticket.Status,
            ticket.RequesterId,
            ticket.AssignedAgentId,
            ticket.CreatedAt,
            ticket.UpdatedAt,
            ticket.FirstResponseDueAt,
            ticket.ResolutionDueAt,
            ticket.FirstRespondedAt,
            ticket.ResolvedAt);
    }
}
