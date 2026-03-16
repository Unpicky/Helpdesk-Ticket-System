using Helpdesk.Application.Attachments.Models;
using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Abstractions.Attachments;

public interface IAttachmentService
{
    Task<AttachmentQueryResult> GetByTicketAsync(
        Guid ticketId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default);

    Task<AttachmentCommandResult> UploadAsync(
        Guid ticketId,
        UploadAttachmentRequest request,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default);

    Task<AttachmentDownloadResult> DownloadAsync(
        Guid ticketId,
        Guid attachmentId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default);

    Task<AttachmentCommandResult> DeleteAsync(
        Guid ticketId,
        Guid attachmentId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default);
}
