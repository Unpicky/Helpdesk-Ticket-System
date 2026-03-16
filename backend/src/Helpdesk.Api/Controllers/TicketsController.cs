using System.Security.Claims;
using Helpdesk.Application.Abstractions.Tickets;
using Helpdesk.Application.Tickets.Models;
using Helpdesk.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Helpdesk.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class TicketsController(ITicketService ticketService) : ControllerBase
{
    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
    {
        var categories = await ticketService.GetCategoriesAsync(cancellationToken);
        return Ok(categories);
    }

    [HttpGet]
    public async Task<IActionResult> GetList(
        [FromQuery] TicketStatus? status,
        [FromQuery] TicketPriority? priority,
        [FromQuery] bool overdueOnly,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var userRole))
        {
            return Unauthorized();
        }

        var tickets = await ticketService.GetListAsync(
            userId,
            userRole,
            status,
            priority,
            overdueOnly,
            cancellationToken);

        return Ok(tickets);
    }

    [HttpGet("{ticketId:guid}")]
    public async Task<IActionResult> GetById(Guid ticketId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var userRole))
        {
            return Unauthorized();
        }

        var result = await ticketService.GetByIdAsync(ticketId, userId, userRole, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    [Authorize(Policy = "RequesterOnly")]
    public async Task<IActionResult> Create([FromBody] CreateTicketRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out _))
        {
            return Unauthorized();
        }

        var result = await ticketService.CreateAsync(request, userId, cancellationToken);

        if (!result.Succeeded)
        {
            return ToActionResult(result);
        }

        return CreatedAtAction(nameof(GetById), new { ticketId = result.Ticket!.Id }, result.Ticket);
    }

    [HttpPut("{ticketId:guid}")]
    public async Task<IActionResult> Update(Guid ticketId, [FromBody] UpdateTicketRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var userRole))
        {
            return Unauthorized();
        }

        var result = await ticketService.UpdateAsync(ticketId, request, userId, userRole, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPut("{ticketId:guid}/assign")]
    [Authorize(Policy = "AgentOnly")]
    public async Task<IActionResult> Assign(Guid ticketId, [FromBody] AssignTicketRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var userRole))
        {
            return Unauthorized();
        }

        var result = await ticketService.AssignAsync(ticketId, request, userId, userRole, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPut("{ticketId:guid}/status")]
    public async Task<IActionResult> ChangeStatus(Guid ticketId, [FromBody] ChangeTicketStatusRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var userRole))
        {
            return Unauthorized();
        }

        var result = await ticketService.ChangeStatusAsync(ticketId, request, userId, userRole, cancellationToken);
        return ToActionResult(result);
    }

    [HttpDelete("{ticketId:guid}")]
    public async Task<IActionResult> Delete(Guid ticketId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var userRole))
        {
            return Unauthorized();
        }

        var result = await ticketService.DeleteAsync(ticketId, userId, userRole, cancellationToken);

        if (!result.Succeeded)
        {
            return ToActionResult(result);
        }

        return NoContent();
    }

    private IActionResult ToActionResult(TicketCommandResult result)
    {
        if (result.Succeeded)
        {
            return Ok(result.Ticket);
        }

        return result.ErrorCode switch
        {
            TicketErrorCodes.NotFound => NotFound(new { error = result.Error }),
            TicketErrorCodes.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { error = result.Error }),
            TicketErrorCodes.Validation => BadRequest(new { error = result.Error }),
            _ => BadRequest(new { error = result.Error ?? "Unknown error." })
        };
    }

    private bool TryGetCurrentUser(out Guid userId, out UserRole userRole)
    {
        userId = Guid.Empty;
        userRole = default;

        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var roleClaim = User.FindFirstValue(ClaimTypes.Role);

        return Guid.TryParse(userIdClaim, out userId)
            && Enum.TryParse(roleClaim, ignoreCase: true, out userRole);
    }
}
