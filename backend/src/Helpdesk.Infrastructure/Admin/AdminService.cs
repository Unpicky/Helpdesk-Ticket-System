using Helpdesk.Application.Abstractions.Admin;
using Helpdesk.Application.Admin.Models;
using Helpdesk.Application.Tickets.Models;
using Helpdesk.Application.Users.Models;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Infrastructure.Admin;

internal sealed class AdminService(HelpdeskDbContext dbContext) : IAdminService
{
    public async Task<IReadOnlyCollection<UserSummaryResponse>> GetUsersAsync(CancellationToken cancellationToken = default)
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

    public async Task<AdminResult<UserSummaryResponse>> UpdateUserRoleAsync(
        Guid userId,
        UpdateUserRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        if (user is null)
        {
            return AdminResult<UserSummaryResponse>.NotFound("User not found.");
        }

        user.Role = request.Role;
        await dbContext.SaveChangesAsync(cancellationToken);

        return AdminResult<UserSummaryResponse>.Success(new UserSummaryResponse(
            user.Id,
            user.Email,
            user.Role.ToString(),
            user.CreatedAt));
    }

    public async Task<IReadOnlyCollection<CategoryResponse>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Categories
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new CategoryResponse(
                x.Id,
                x.Name,
                x.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<AdminResult<CategoryResponse>> CreateCategoryAsync(
        CreateCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            return AdminResult<CategoryResponse>.Validation("Category name is required.");
        }

        var normalized = name.ToLowerInvariant();

        var exists = await dbContext.Categories
            .AsNoTracking()
            .AnyAsync(x => x.Name.ToLower() == normalized, cancellationToken);

        if (exists)
        {
            return AdminResult<CategoryResponse>.Conflict("Category already exists.");
        }

        var category = new Category
        {
            Name = name,
            CreatedAt = DateTimeOffset.UtcNow
        };

        dbContext.Categories.Add(category);
        await dbContext.SaveChangesAsync(cancellationToken);

        return AdminResult<CategoryResponse>.Success(new CategoryResponse(
            category.Id,
            category.Name,
            category.CreatedAt));
    }

    public async Task<AdminResult<CategoryResponse>> UpdateCategoryAsync(
        Guid categoryId,
        UpdateCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var category = await dbContext.Categories
            .SingleOrDefaultAsync(x => x.Id == categoryId, cancellationToken);

        if (category is null)
        {
            return AdminResult<CategoryResponse>.NotFound("Category not found.");
        }

        var name = request.Name.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            return AdminResult<CategoryResponse>.Validation("Category name is required.");
        }

        var normalized = name.ToLowerInvariant();

        var duplicate = await dbContext.Categories
            .AsNoTracking()
            .AnyAsync(x => x.Id != categoryId && x.Name.ToLower() == normalized, cancellationToken);

        if (duplicate)
        {
            return AdminResult<CategoryResponse>.Conflict("Category name is already in use.");
        }

        category.Name = name;
        await dbContext.SaveChangesAsync(cancellationToken);

        return AdminResult<CategoryResponse>.Success(new CategoryResponse(
            category.Id,
            category.Name,
            category.CreatedAt));
    }

    public async Task<AdminResult<bool>> DeleteCategoryAsync(Guid categoryId, CancellationToken cancellationToken = default)
    {
        var category = await dbContext.Categories
            .SingleOrDefaultAsync(x => x.Id == categoryId, cancellationToken);

        if (category is null)
        {
            return AdminResult<bool>.NotFound("Category not found.");
        }

        var inUse = await dbContext.Tickets
            .AsNoTracking()
            .AnyAsync(x => x.CategoryId == categoryId, cancellationToken);

        if (inUse)
        {
            return AdminResult<bool>.Validation("Cannot delete category because it is used by existing tickets.");
        }

        dbContext.Categories.Remove(category);
        await dbContext.SaveChangesAsync(cancellationToken);

        return AdminResult<bool>.Success(true);
    }

    public async Task<IReadOnlyCollection<TicketSummaryResponse>> GetTicketsAsync(
        TicketStatus? status,
        TicketPriority? priority,
        bool overdueOnly,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Tickets
            .AsNoTracking()
            .Include(x => x.Category)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        if (priority.HasValue)
        {
            query = query.Where(x => x.Priority == priority.Value);
        }

        if (overdueOnly)
        {
            var now = DateTimeOffset.UtcNow;
            query = query.Where(x =>
                x.ResolutionDueAt.HasValue &&
                x.ResolutionDueAt < now &&
                x.Status != TicketStatus.Resolved &&
                x.Status != TicketStatus.Closed);
        }

        return await query
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new TicketSummaryResponse(
                x.Id,
                x.Title,
                x.CategoryId,
                x.Category != null ? x.Category.Name : string.Empty,
                x.Priority,
                x.Status,
                x.RequesterId,
                x.AssignedAgentId,
                x.CreatedAt,
                x.UpdatedAt,
                x.ResolutionDueAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<SlaSettingResponse>> GetSlaSettingsAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.SlaSettings
            .AsNoTracking()
            .OrderBy(x => x.Priority)
            .Select(x => new SlaSettingResponse(
                x.Id,
                x.Priority,
                x.FirstResponseTargetMinutes,
                x.ResolutionTargetMinutes,
                x.UpdatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<AdminResult<SlaSettingResponse>> UpdateSlaSettingAsync(
        TicketPriority priority,
        UpdateSlaSettingRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.FirstResponseTargetMinutes <= 0 || request.ResolutionTargetMinutes <= 0)
        {
            return AdminResult<SlaSettingResponse>.Validation("SLA values must be positive.");
        }

        var setting = await dbContext.SlaSettings
            .SingleOrDefaultAsync(x => x.Priority == priority, cancellationToken);

        if (setting is null)
        {
            setting = new SlaSetting
            {
                Priority = priority,
                FirstResponseTargetMinutes = request.FirstResponseTargetMinutes,
                ResolutionTargetMinutes = request.ResolutionTargetMinutes,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            dbContext.SlaSettings.Add(setting);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        else
        {
            setting.FirstResponseTargetMinutes = request.FirstResponseTargetMinutes;
            setting.ResolutionTargetMinutes = request.ResolutionTargetMinutes;
            setting.UpdatedAt = DateTimeOffset.UtcNow;

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return AdminResult<SlaSettingResponse>.Success(new SlaSettingResponse(
            setting.Id,
            setting.Priority,
            setting.FirstResponseTargetMinutes,
            setting.ResolutionTargetMinutes,
            setting.UpdatedAt));
    }
}
