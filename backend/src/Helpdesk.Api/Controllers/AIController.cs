using System.Security.Claims;
using Helpdesk.Application.AI.Models;
using Helpdesk.Application.Abstractions.AI;
using Helpdesk.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Helpdesk.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class AIController(IAiAssistantService aiAssistantService) : ControllerBase
{
    [HttpPost("classify")]
    public async Task<IActionResult> ClassifyTicket(
        [FromBody] ClassifyTicketRequest request,
        CancellationToken cancellationToken)
    {
        var result = await aiAssistantService.ClassifyTicketAsync(request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("tickets/{ticketId:guid}/draft-reply")]
    public async Task<IActionResult> DraftReply(Guid ticketId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var userRole))
        {
            return Unauthorized();
        }

        var result = await aiAssistantService.DraftReplyAsync(ticketId, userId, userRole, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("tickets/{ticketId:guid}/summarize")]
    public async Task<IActionResult> SummarizeThread(Guid ticketId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var userRole))
        {
            return Unauthorized();
        }

        var result = await aiAssistantService.SummarizeThreadAsync(ticketId, userId, userRole, cancellationToken);
        return ToActionResult(result);
    }

    private IActionResult ToActionResult<T>(AiResult<T> result)
    {
        if (result.Succeeded)
        {
            return Ok(result.Data);
        }

        return result.ErrorCode switch
        {
            AiErrorCodes.NotFound => NotFound(new { error = result.Error }),
            AiErrorCodes.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { error = result.Error }),
            AiErrorCodes.Validation => BadRequest(new { error = result.Error }),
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
