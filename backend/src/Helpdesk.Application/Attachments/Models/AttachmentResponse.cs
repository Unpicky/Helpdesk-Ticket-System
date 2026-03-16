namespace Helpdesk.Application.Attachments.Models;

public sealed record AttachmentResponse(
    Guid Id,
    Guid TicketId,
    string FileName,
    DateTimeOffset UploadedAt);
