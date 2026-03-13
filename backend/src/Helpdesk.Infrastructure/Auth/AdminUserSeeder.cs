using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Helpdesk.Infrastructure.Auth;

internal sealed class AdminUserSeeder(
    HelpdeskDbContext dbContext,
    IOptions<SeedAdminOptions> options) : IAdminUserSeeder
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var seedOptions = options.Value;

        if (!seedOptions.Enabled)
        {
            return;
        }

        var email = seedOptions.Email.Trim().ToLowerInvariant();
        var password = seedOptions.Password.Trim();

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            return;
        }

        var existing = await dbContext.Users
            .SingleOrDefaultAsync(x => x.Email == email, cancellationToken);

        if (existing is null)
        {
            var admin = new User
            {
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                Role = UserRole.Admin,
                CreatedAt = DateTimeOffset.UtcNow
            };

            dbContext.Users.Add(admin);
            await dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        if (existing.Role != UserRole.Admin)
        {
            existing.Role = UserRole.Admin;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
