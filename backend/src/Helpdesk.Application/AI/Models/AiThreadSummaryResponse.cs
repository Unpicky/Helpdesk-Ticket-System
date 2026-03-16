namespace Helpdesk.Application.AI.Models;

public sealed record AiThreadSummaryResponse(
    bool Available,
    string? Summary,
    string? Message);
