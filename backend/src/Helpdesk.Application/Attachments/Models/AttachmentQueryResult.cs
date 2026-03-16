namespace Helpdesk.Application.Attachments.Models;

public sealed record AttachmentQueryResult(
    bool Succeeded,
    IReadOnlyCollection<AttachmentResponse>? Attachments,
    string? ErrorCode,
    string? Error)
{
    public static AttachmentQueryResult Success(IReadOnlyCollection<AttachmentResponse> attachments)
        => new(true, attachments, null, null);

    public static AttachmentQueryResult NotFound(string message = "Ticket not found.")
        => new(false, null, AttachmentErrorCodes.NotFound, message);

    public static AttachmentQueryResult Forbidden(string message = "Operation is not allowed.")
        => new(false, null, AttachmentErrorCodes.Forbidden, message);
}
