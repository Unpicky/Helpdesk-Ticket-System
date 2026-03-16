namespace Helpdesk.Application.Attachments.Models;

public sealed record AttachmentCommandResult(
    bool Succeeded,
    AttachmentResponse? Attachment,
    string? ErrorCode,
    string? Error)
{
    public static AttachmentCommandResult Success(AttachmentResponse attachment)
        => new(true, attachment, null, null);

    public static AttachmentCommandResult NotFound(string message = "Attachment or ticket not found.")
        => new(false, null, AttachmentErrorCodes.NotFound, message);

    public static AttachmentCommandResult Forbidden(string message = "Operation is not allowed.")
        => new(false, null, AttachmentErrorCodes.Forbidden, message);

    public static AttachmentCommandResult Validation(string message)
        => new(false, null, AttachmentErrorCodes.Validation, message);
}
