namespace Helpdesk.Application.Auth.Models;

public sealed record AuthTokenResponse(
    Guid UserId,
    string Email,
    string Role,
    string AccessToken,
    DateTimeOffset ExpiresAtUtc);
