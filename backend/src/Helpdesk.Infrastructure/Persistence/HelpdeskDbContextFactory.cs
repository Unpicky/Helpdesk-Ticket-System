using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Helpdesk.Infrastructure.Persistence;

public sealed class HelpdeskDbContextFactory : IDesignTimeDbContextFactory<HelpdeskDbContext>
{
    public HelpdeskDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<HelpdeskDbContext>();

        var connectionString = Environment.GetEnvironmentVariable("HELPDESK_CONNECTION_STRING")
            ?? "Host=localhost;Port=5432;Database=helpdesk;Username=postgres;Password=postgres";

        optionsBuilder.UseNpgsql(connectionString);

        return new HelpdeskDbContext(optionsBuilder.Options);
    }
}
