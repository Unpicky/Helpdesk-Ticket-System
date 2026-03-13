using Helpdesk.Application.Auth.Models;

namespace Helpdesk.Application.Abstractions.Auth;

public interface IAuthService
{
    Task<AuthResult> RegisterRequesterAsync(RegisterRequest request, CancellationToken cancellationToken = default);

    Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
}
