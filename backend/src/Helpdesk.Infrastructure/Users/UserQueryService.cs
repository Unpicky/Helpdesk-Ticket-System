using Helpdesk.Application.Abstractions.Users;
using Helpdesk.Application.Users.Models;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Infrastructure.Users;

internal sealed class UserQueryService(HelpdeskDbContext dbContext) : IUserQueryService
{
    public async Task<IReadOnlyCollection<UserSummaryResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Users
            .AsNoTracking()
            .OrderBy(x => x.CreatedAt)
            .Select(x => new UserSummaryResponse(
                x.Id,
                x.Email,
                x.Role.ToString(),
                x.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}
