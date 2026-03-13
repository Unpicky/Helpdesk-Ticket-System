using System.Security.Claims;
using Helpdesk.Application.Abstractions.Comments;
using Helpdesk.Application.Comments.Models;
using Helpdesk.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Helpdesk.Api.Controllers;

[ApiController]
[Route("api/tickets/{ticketId:guid}/comments")]
[Authorize]
public sealed class CommentsController(ICommentService commentService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetByTicket(Guid ticketId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var userRole))
        {
            return Unauthorized();
        }

        var result = await commentService.GetByTicketAsync(ticketId, userId, userRole, cancellationToken);

        if (!result.Succeeded)
        {
            return ToActionResult(result);
        }

        return Ok(result.Comments);
    }

    [HttpPost]
    public async Task<IActionResult> Add(Guid ticketId, [FromBody] CreateCommentRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var userRole))
        {
            return Unauthorized();
        }

        var result = await commentService.AddAsync(ticketId, request, userId, userRole, cancellationToken);

        if (!result.Succeeded)
        {
            return ToActionResult(result);
        }

        return Ok(result.Comment);
    }

    private IActionResult ToActionResult(CommentQueryResult result)
    {
        return result.ErrorCode switch
        {
            CommentErrorCodes.NotFound => NotFound(new { error = result.Error }),
            CommentErrorCodes.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { error = result.Error }),
            _ => BadRequest(new { error = result.Error ?? "Unknown error." })
        };
    }

    private IActionResult ToActionResult(CommentCommandResult result)
    {
        return result.ErrorCode switch
        {
            CommentErrorCodes.NotFound => NotFound(new { error = result.Error }),
            CommentErrorCodes.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { error = result.Error }),
            CommentErrorCodes.Validation => BadRequest(new { error = result.Error }),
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
