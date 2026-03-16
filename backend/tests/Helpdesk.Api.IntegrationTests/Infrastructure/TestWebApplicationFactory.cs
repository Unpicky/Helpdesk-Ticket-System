using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Helpdesk.Api.IntegrationTests.Infrastructure;

public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string databaseName = $"helpdesk-tests-{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:PostgreSql"] = "Host=localhost;Port=5432;Database=helpdesk_tests;Username=test;Password=test",
                ["SeedAdmin:Enabled"] = "true",
                ["SeedAdmin:Email"] = "admin@helpdesk.local",
                ["SeedAdmin:Password"] = "Admin123!",
                ["AiService:Enabled"] = "true",
                ["AiService:BaseUrl"] = "http://127.0.0.1:1",
                ["AiService:TimeoutSeconds"] = "5",
                ["Cors:AllowedOrigins:0"] = "http://localhost:5173"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<HelpdeskDbContext>>();
            services.RemoveAll<HelpdeskDbContext>();

            services.AddDbContext<HelpdeskDbContext>(options =>
                options.UseInMemoryDatabase(databaseName));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>();
        dbContext.Database.EnsureDeleted();
        dbContext.Database.EnsureCreated();

        var seeder = scope.ServiceProvider.GetRequiredService<IAdminUserSeeder>();
        seeder.SeedAsync().GetAwaiter().GetResult();

        return host;
    }
}
