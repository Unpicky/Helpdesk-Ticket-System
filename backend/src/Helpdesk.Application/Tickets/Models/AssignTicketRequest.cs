namespace Helpdesk.Application.Tickets.Models;

public sealed class AssignTicketRequest
{
    public Guid? AssignedAgentId { get; init; }
}
