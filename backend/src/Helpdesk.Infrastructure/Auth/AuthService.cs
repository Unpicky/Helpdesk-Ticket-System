using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Auth.Models;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Infrastructure.Auth;

internal sealed class AuthService(
    HelpdeskDbContext dbContext,
    JwtTokenGenerator jwtTokenGenerator) : IAuthService
{
    public async Task<AuthResult> RegisterRequesterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(normalizedEmail))
        {
            return AuthResult.Failure("Email is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
        {
            return AuthResult.Failure("Password must be at least 8 characters long.");
        }

        var exists = await dbContext.Users
            .AsNoTracking()
            .AnyAsync(x => x.Email == normalizedEmail, cancellationToken);

        if (exists)
        {
            return AuthResult.Failure("A user with this email already exists.");
        }

        var user = new User
        {
            Email = normalizedEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = UserRole.Requester,
            CreatedAt = DateTimeOffset.UtcNow
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        var (token, expiresAtUtc) = jwtTokenGenerator.Generate(user);

        return AuthResult.Success(new AuthTokenResponse(
            user.Id,
            user.Email,
            user.Role.ToString(),
            token,
            expiresAtUtc));
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var user = await dbContext.Users
            .SingleOrDefaultAsync(x => x.Email == normalizedEmail, cancellationToken);

        if (user is null)
        {
            return AuthResult.Failure("Invalid email or password.");
        }

        var passwordOk = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);

        if (!passwordOk)
        {
            return AuthResult.Failure("Invalid email or password.");
        }

        var (token, expiresAtUtc) = jwtTokenGenerator.Generate(user);

        return AuthResult.Success(new AuthTokenResponse(
            user.Id,
            user.Email,
            user.Role.ToString(),
            token,
            expiresAtUtc));
    }
}
