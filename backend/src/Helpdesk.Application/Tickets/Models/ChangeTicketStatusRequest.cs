using System.ComponentModel.DataAnnotations;
using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Tickets.Models;

public sealed class ChangeTicketStatusRequest
{
    [Required]
    public TicketStatus Status { get; init; }
}
