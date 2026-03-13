namespace Helpdesk.Application.Tickets.Models;

public sealed record TicketCommandResult(
    bool Succeeded,
    TicketDetailsResponse? Ticket,
    string? ErrorCode,
    string? Error)
{
    public static TicketCommandResult Success(TicketDetailsResponse ticket)
        => new(true, ticket, null, null);

    public static TicketCommandResult NotFound(string message = "Ticket not found.")
        => new(false, null, TicketErrorCodes.NotFound, message);

    public static TicketCommandResult Forbidden(string message = "Operation is not allowed.")
        => new(false, null, TicketErrorCodes.Forbidden, message);

    public static TicketCommandResult Validation(string message)
        => new(false, null, TicketErrorCodes.Validation, message);
}
