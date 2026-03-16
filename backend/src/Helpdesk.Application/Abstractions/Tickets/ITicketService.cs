using Helpdesk.Application.Tickets.Models;
using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Abstractions.Tickets;

public interface ITicketService
{
    Task<IReadOnlyCollection<TicketCategoryResponse>> GetCategoriesAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<TicketSummaryResponse>> GetListAsync(
        Guid actorId,
        UserRole actorRole,
        TicketStatus? status,
        TicketPriority? priority,
        bool overdueOnly,
        CancellationToken cancellationToken = default);

    Task<TicketCommandResult> GetByIdAsync(
        Guid ticketId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default);

    Task<TicketCommandResult> CreateAsync(
        CreateTicketRequest request,
        Guid requesterId,
        CancellationToken cancellationToken = default);

    Task<TicketCommandResult> UpdateAsync(
        Guid ticketId,
        UpdateTicketRequest request,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default);

    Task<TicketCommandResult> AssignAsync(
        Guid ticketId,
        AssignTicketRequest request,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default);

    Task<TicketCommandResult> ChangeStatusAsync(
        Guid ticketId,
        ChangeTicketStatusRequest request,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default);

    Task<TicketCommandResult> DeleteAsync(
        Guid ticketId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default);
}
