namespace Helpdesk.Application.Users.Models;

public sealed record UserSummaryResponse(
    Guid Id,
    string Email,
    string Role,
    DateTimeOffset CreatedAt);
