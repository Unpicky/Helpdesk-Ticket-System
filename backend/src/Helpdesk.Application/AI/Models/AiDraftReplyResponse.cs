namespace Helpdesk.Application.AI.Models;

public sealed record AiDraftReplyResponse(
    bool Available,
    string? Draft,
    double? Confidence,
    string? Message);
