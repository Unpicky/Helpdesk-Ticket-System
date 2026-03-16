namespace Helpdesk.Infrastructure.Attachments;

public sealed class AttachmentOptions
{
    public const string SectionName = "Attachments";

    public string RootPath { get; init; } = "storage/attachments";
    public long MaxFileSizeBytes { get; init; } = 10 * 1024 * 1024;

    public string[] AllowedExtensions { get; init; } = new[]
    {
        ".png",
        ".jpg",
        ".jpeg",
        ".gif",
        ".webp",
        ".bmp",
        ".pdf",
        ".log",
        ".txt"
    };
}
