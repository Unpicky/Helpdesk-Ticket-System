using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Comments;
using Helpdesk.Application.Abstractions.Tickets;
using Helpdesk.Application.Abstractions.Users;
using Helpdesk.Infrastructure.Auth;
using Helpdesk.Infrastructure.Comments;
using Helpdesk.Infrastructure.Persistence;
using Helpdesk.Infrastructure.Tickets;
using Helpdesk.Infrastructure.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Helpdesk.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("PostgreSql");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'PostgreSql' is not configured.");
        }

        services.AddDbContext<HelpdeskDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsAssembly(typeof(HelpdeskDbContext).Assembly.FullName)));

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<SeedAdminOptions>(configuration.GetSection(SeedAdminOptions.SectionName));

        services.AddScoped<JwtTokenGenerator>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAdminUserSeeder, AdminUserSeeder>();
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<ITicketService, TicketService>();
        services.AddScoped<IUserQueryService, UserQueryService>();

        return services;
    }
}
