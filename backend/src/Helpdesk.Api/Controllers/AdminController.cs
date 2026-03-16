using Helpdesk.Application.Abstractions.Admin;
using Helpdesk.Application.Admin.Models;
using Helpdesk.Application.Tickets.Models;
using Helpdesk.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Helpdesk.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminController(IAdminService adminService) : ControllerBase
{
    [HttpGet("users")]
    public async Task<IActionResult> GetUsers(CancellationToken cancellationToken)
    {
        var users = await adminService.GetUsersAsync(cancellationToken);
        return Ok(users);
    }

    [HttpPut("users/{userId:guid}/role")]
    public async Task<IActionResult> UpdateUserRole(
        Guid userId,
        [FromBody] UpdateUserRoleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await adminService.UpdateUserRoleAsync(userId, request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
    {
        var categories = await adminService.GetCategoriesAsync(cancellationToken);
        return Ok(categories);
    }

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory([FromBody] CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        var result = await adminService.CreateCategoryAsync(request, cancellationToken);

        if (!result.Succeeded)
        {
            return ToActionResult(result);
        }

        return CreatedAtAction(nameof(GetCategories), routeValues: null, value: result.Data);
    }

    [HttpPut("categories/{categoryId:guid}")]
    public async Task<IActionResult> UpdateCategory(
        Guid categoryId,
        [FromBody] UpdateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await adminService.UpdateCategoryAsync(categoryId, request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpDelete("categories/{categoryId:guid}")]
    public async Task<IActionResult> DeleteCategory(Guid categoryId, CancellationToken cancellationToken)
    {
        var result = await adminService.DeleteCategoryAsync(categoryId, cancellationToken);

        if (!result.Succeeded)
        {
            return ToActionResult(result);
        }

        return NoContent();
    }

    [HttpGet("tickets")]
    public async Task<IActionResult> GetTickets(
        [FromQuery] TicketStatus? status,
        [FromQuery] TicketPriority? priority,
        [FromQuery] bool overdueOnly,
        CancellationToken cancellationToken)
    {
        var tickets = await adminService.GetTicketsAsync(status, priority, overdueOnly, cancellationToken);
        return Ok(tickets);
    }

    [HttpGet("sla-settings")]
    public async Task<IActionResult> GetSlaSettings(CancellationToken cancellationToken)
    {
        var settings = await adminService.GetSlaSettingsAsync(cancellationToken);
        return Ok(settings);
    }

    [HttpPut("sla-settings/{priority}")]
    public async Task<IActionResult> UpdateSlaSetting(
        TicketPriority priority,
        [FromBody] UpdateSlaSettingRequest request,
        CancellationToken cancellationToken)
    {
        var result = await adminService.UpdateSlaSettingAsync(priority, request, cancellationToken);
        return ToActionResult(result);
    }

    private IActionResult ToActionResult<T>(AdminResult<T> result)
    {
        if (result.Succeeded)
        {
            return Ok(result.Data);
        }

        return result.ErrorCode switch
        {
            AdminErrorCodes.NotFound => NotFound(new { error = result.Error }),
            AdminErrorCodes.Validation => BadRequest(new { error = result.Error }),
            AdminErrorCodes.Conflict => Conflict(new { error = result.Error }),
            _ => BadRequest(new { error = result.Error ?? "Unknown error." })
        };
    }
}
