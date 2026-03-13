using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Tickets.Models;

public sealed record TicketDetailsResponse(
    Guid Id,
    string Title,
    string Description,
    Guid CategoryId,
    string CategoryName,
    TicketPriority Priority,
    TicketStatus Status,
    Guid RequesterId,
    Guid? AssignedAgentId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? FirstResponseDueAt,
    DateTimeOffset? ResolutionDueAt,
    DateTimeOffset? FirstRespondedAt,
    DateTimeOffset? ResolvedAt);
