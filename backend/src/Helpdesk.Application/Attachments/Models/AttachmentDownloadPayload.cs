namespace Helpdesk.Application.Attachments.Models;

public sealed record AttachmentDownloadPayload(
    string PhysicalPath,
    string FileName,
    string ContentType);
