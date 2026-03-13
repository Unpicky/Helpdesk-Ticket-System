using System.ComponentModel.DataAnnotations;
using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Tickets.Models;

public sealed class UpdateTicketRequest
{
    [MaxLength(200)]
    public string? Title { get; init; }

    [MaxLength(4000)]
    public string? Description { get; init; }

    public Guid? CategoryId { get; init; }

    public TicketPriority? Priority { get; init; }

    public DateTimeOffset? FirstResponseDueAt { get; init; }

    public DateTimeOffset? ResolutionDueAt { get; init; }
}
