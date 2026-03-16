using System.Security.Claims;
using Helpdesk.Application.Abstractions.Attachments;
using Helpdesk.Application.Attachments.Models;
using Helpdesk.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Helpdesk.Api.Controllers;

[ApiController]
[Route("api/tickets/{ticketId:guid}/attachments")]
[Authorize]
public sealed class AttachmentsController(IAttachmentService attachmentService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetByTicket(Guid ticketId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var userRole))
        {
            return Unauthorized();
        }

        var result = await attachmentService.GetByTicketAsync(ticketId, userId, userRole, cancellationToken);

        if (!result.Succeeded)
        {
            return ToActionResult(result);
        }

        return Ok(result.Attachments);
    }

    [HttpPost]
    public async Task<IActionResult> Upload(Guid ticketId, [FromForm] IFormFile? file, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var userRole))
        {
            return Unauthorized();
        }

        if (file is null || file.Length <= 0)
        {
            return BadRequest(new { error = "File is required." });
        }

        await using var stream = file.OpenReadStream();

        var request = new UploadAttachmentRequest
        {
            FileName = file.FileName,
            ContentType = file.ContentType,
            FileSize = file.Length,
            Content = stream
        };

        var result = await attachmentService.UploadAsync(ticketId, request, userId, userRole, cancellationToken);

        if (!result.Succeeded)
        {
            return ToActionResult(result);
        }

        return CreatedAtAction(
            nameof(Download),
            new { ticketId, attachmentId = result.Attachment!.Id },
            result.Attachment);
    }

    [HttpGet("{attachmentId:guid}")]
    public async Task<IActionResult> Download(Guid ticketId, Guid attachmentId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var userRole))
        {
            return Unauthorized();
        }

        var result = await attachmentService.DownloadAsync(ticketId, attachmentId, userId, userRole, cancellationToken);

        if (!result.Succeeded)
        {
            return ToActionResult(result);
        }

        var payload = result.Payload!;

        return PhysicalFile(
            payload.PhysicalPath,
            payload.ContentType,
            fileDownloadName: payload.FileName,
            enableRangeProcessing: true);
    }

    [HttpDelete("{attachmentId:guid}")]
    public async Task<IActionResult> Delete(Guid ticketId, Guid attachmentId, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var userRole))
        {
            return Unauthorized();
        }

        var result = await attachmentService.DeleteAsync(ticketId, attachmentId, userId, userRole, cancellationToken);

        if (!result.Succeeded)
        {
            return ToActionResult(result);
        }

        return NoContent();
    }

    private IActionResult ToActionResult(AttachmentQueryResult result)
    {
        return result.ErrorCode switch
        {
            AttachmentErrorCodes.NotFound => NotFound(new { error = result.Error }),
            AttachmentErrorCodes.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { error = result.Error }),
            AttachmentErrorCodes.Validation => BadRequest(new { error = result.Error }),
            _ => BadRequest(new { error = result.Error ?? "Unknown error." })
        };
    }

    private IActionResult ToActionResult(AttachmentCommandResult result)
    {
        return result.ErrorCode switch
        {
            AttachmentErrorCodes.NotFound => NotFound(new { error = result.Error }),
            AttachmentErrorCodes.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { error = result.Error }),
            AttachmentErrorCodes.Validation => BadRequest(new { error = result.Error }),
            _ => BadRequest(new { error = result.Error ?? "Unknown error." })
        };
    }

    private IActionResult ToActionResult(AttachmentDownloadResult result)
    {
        return result.ErrorCode switch
        {
            AttachmentErrorCodes.NotFound => NotFound(new { error = result.Error }),
            AttachmentErrorCodes.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { error = result.Error }),
            AttachmentErrorCodes.Validation => BadRequest(new { error = result.Error }),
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
