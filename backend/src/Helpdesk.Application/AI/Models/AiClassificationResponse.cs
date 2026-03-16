using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.AI.Models;

public sealed record AiClassificationResponse(
    bool Available,
    string? Category,
    TicketPriority? Priority,
    IReadOnlyCollection<string> Tags,
    double? Confidence,
    string? Message);
