namespace Helpdesk.Application.Auth.Models;

public sealed record AuthResult(
    bool Succeeded,
    AuthTokenResponse? Token,
    string? Error)
{
    public static AuthResult Success(AuthTokenResponse token) => new(true, token, null);

    public static AuthResult Failure(string error) => new(false, null, error);
}
