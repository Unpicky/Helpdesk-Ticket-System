using Helpdesk.Application.Admin.Models;
using Helpdesk.Application.Tickets.Models;
using Helpdesk.Application.Users.Models;
using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Abstractions.Admin;

public interface IAdminService
{
    Task<IReadOnlyCollection<UserSummaryResponse>> GetUsersAsync(CancellationToken cancellationToken = default);

    Task<AdminResult<UserSummaryResponse>> UpdateUserRoleAsync(
        Guid userId,
        UpdateUserRoleRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<CategoryResponse>> GetCategoriesAsync(CancellationToken cancellationToken = default);

    Task<AdminResult<CategoryResponse>> CreateCategoryAsync(
        CreateCategoryRequest request,
        CancellationToken cancellationToken = default);

    Task<AdminResult<CategoryResponse>> UpdateCategoryAsync(
        Guid categoryId,
        UpdateCategoryRequest request,
        CancellationToken cancellationToken = default);

    Task<AdminResult<bool>> DeleteCategoryAsync(Guid categoryId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<TicketSummaryResponse>> GetTicketsAsync(
        TicketStatus? status,
        TicketPriority? priority,
        bool overdueOnly,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<SlaSettingResponse>> GetSlaSettingsAsync(CancellationToken cancellationToken = default);

    Task<AdminResult<SlaSettingResponse>> UpdateSlaSettingAsync(
        TicketPriority priority,
        UpdateSlaSettingRequest request,
        CancellationToken cancellationToken = default);
}
