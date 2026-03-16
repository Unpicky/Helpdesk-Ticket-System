namespace Helpdesk.Application.Attachments.Models;

public sealed record AttachmentDownloadResult(
    bool Succeeded,
    AttachmentDownloadPayload? Payload,
    string? ErrorCode,
    string? Error)
{
    public static AttachmentDownloadResult Success(AttachmentDownloadPayload payload)
        => new(true, payload, null, null);

    public static AttachmentDownloadResult NotFound(string message = "Attachment or ticket not found.")
        => new(false, null, AttachmentErrorCodes.NotFound, message);

    public static AttachmentDownloadResult Forbidden(string message = "Operation is not allowed.")
        => new(false, null, AttachmentErrorCodes.Forbidden, message);

    public static AttachmentDownloadResult Validation(string message)
        => new(false, null, AttachmentErrorCodes.Validation, message);
}
