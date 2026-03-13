namespace Helpdesk.Application.Abstractions.Auth;

public interface IAdminUserSeeder
{
    Task SeedAsync(CancellationToken cancellationToken = default);
}
