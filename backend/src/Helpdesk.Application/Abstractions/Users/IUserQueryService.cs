using Helpdesk.Application.Users.Models;

namespace Helpdesk.Application.Abstractions.Users;

public interface IUserQueryService
{
    Task<IReadOnlyCollection<UserSummaryResponse>> GetAllAsync(CancellationToken cancellationToken = default);
}
