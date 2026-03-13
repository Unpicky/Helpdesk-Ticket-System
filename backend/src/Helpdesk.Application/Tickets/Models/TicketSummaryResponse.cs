using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Tickets.Models;

public sealed record TicketSummaryResponse(
    Guid Id,
    string Title,
    Guid CategoryId,
    string CategoryName,
    TicketPriority Priority,
    TicketStatus Status,
    Guid RequesterId,
    Guid? AssignedAgentId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? ResolutionDueAt);
