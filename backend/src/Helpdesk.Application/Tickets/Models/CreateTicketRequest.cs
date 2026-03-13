using System.ComponentModel.DataAnnotations;
using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Tickets.Models;

public sealed class CreateTicketRequest
{
    [Required]
    [MaxLength(200)]
    public string Title { get; init; } = string.Empty;

    [Required]
    [MaxLength(4000)]
    public string Description { get; init; } = string.Empty;

    [Required]
    public Guid CategoryId { get; init; }

    public TicketPriority Priority { get; init; } = TicketPriority.Medium;

    public DateTimeOffset? FirstResponseDueAt { get; init; }

    public DateTimeOffset? ResolutionDueAt { get; init; }
}
