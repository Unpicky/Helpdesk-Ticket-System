using Helpdesk.Application.Abstractions.AI;
using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Admin;
using Helpdesk.Application.Abstractions.Attachments;
using Helpdesk.Application.Abstractions.Comments;
using Helpdesk.Application.Abstractions.Tickets;
using Helpdesk.Application.Abstractions.Users;
using Helpdesk.Infrastructure.AI;
using Helpdesk.Infrastructure.Admin;
using Helpdesk.Infrastructure.Auth;
using Helpdesk.Infrastructure.Attachments;
using Helpdesk.Infrastructure.Comments;
using Helpdesk.Infrastructure.Persistence;
using Helpdesk.Infrastructure.Tickets;
using Helpdesk.Infrastructure.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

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
        services.Configure<AttachmentOptions>(configuration.GetSection(AttachmentOptions.SectionName));
        services.Configure<AiServiceOptions>(configuration.GetSection(AiServiceOptions.SectionName));

        services.AddHttpClient(AiServiceOptions.HttpClientName, (serviceProvider, client) =>
        {
            var aiOptions = serviceProvider.GetRequiredService<IOptions<AiServiceOptions>>().Value;

            if (Uri.TryCreate(aiOptions.BaseUrl, UriKind.Absolute, out var baseUri))
            {
                client.BaseAddress = baseUri;
            }

            var timeoutSeconds = Math.Clamp(aiOptions.TimeoutSeconds, 5, 120);
            client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
        });

        services.AddScoped<JwtTokenGenerator>();
        services.AddScoped<IAiAssistantService, AiAssistantService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAdminUserSeeder, AdminUserSeeder>();
        services.AddScoped<IAttachmentService, AttachmentService>();
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<ITicketService, TicketService>();
        services.AddScoped<IUserQueryService, UserQueryService>();

        return services;
    }
}
