using Helpdesk.Application.Abstractions.Attachments;
using Helpdesk.Application.Attachments.Models;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Helpdesk.Infrastructure.Attachments;

internal sealed class AttachmentService(
    HelpdeskDbContext dbContext,
    IOptions<AttachmentOptions> options) : IAttachmentService
{
    public async Task<AttachmentQueryResult> GetByTicketAsync(
        Guid ticketId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default)
    {
        var ticket = await dbContext.Tickets
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == ticketId, cancellationToken);

        if (ticket is null)
        {
            return AttachmentQueryResult.NotFound();
        }

        if (!CanReadTicket(ticket, actorId, actorRole))
        {
            return AttachmentQueryResult.Forbidden();
        }

        var rows = await dbContext.Attachments
            .AsNoTracking()
            .Where(x => x.TicketId == ticketId)
            .OrderBy(x => x.UploadedAt)
            .ToListAsync(cancellationToken);

        var attachments = rows
            .Select(x => new AttachmentResponse(
                x.Id,
                x.TicketId,
                ExtractOriginalFileName(x.FilePath),
                x.UploadedAt))
            .ToList();

        return AttachmentQueryResult.Success(attachments);
    }

    public async Task<AttachmentCommandResult> UploadAsync(
        Guid ticketId,
        UploadAttachmentRequest request,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default)
    {
        var ticket = await dbContext.Tickets
            .SingleOrDefaultAsync(x => x.Id == ticketId, cancellationToken);

        if (ticket is null)
        {
            return AttachmentCommandResult.NotFound("Ticket not found.");
        }

        if (!CanReadTicket(ticket, actorId, actorRole))
        {
            return AttachmentCommandResult.Forbidden();
        }

        if (request.Content == Stream.Null || request.FileSize <= 0)
        {
            return AttachmentCommandResult.Validation("File is required.");
        }

        var attachmentOptions = options.Value;

        if (request.FileSize > attachmentOptions.MaxFileSizeBytes)
        {
            return AttachmentCommandResult.Validation($"File size exceeds {attachmentOptions.MaxFileSizeBytes} bytes.");
        }

        var sanitizedFileName = SanitizeFileName(request.FileName);

        if (string.IsNullOrWhiteSpace(sanitizedFileName))
        {
            return AttachmentCommandResult.Validation("Invalid file name.");
        }

        var extension = Path.GetExtension(sanitizedFileName).ToLowerInvariant();
        var allowedExtensions = new HashSet<string>(
            attachmentOptions.AllowedExtensions.Select(x => x.ToLowerInvariant()),
            StringComparer.OrdinalIgnoreCase);

        if (!allowedExtensions.Contains(extension))
        {
            return AttachmentCommandResult.Validation($"File extension '{extension}' is not allowed.");
        }

        var relativePath = BuildRelativePath(ticketId, sanitizedFileName);
        var physicalPath = ResolvePhysicalPath(relativePath);

        Directory.CreateDirectory(Path.GetDirectoryName(physicalPath)!);

        try
        {
            await using var fs = new FileStream(
                physicalPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                useAsync: true);

            await request.Content.CopyToAsync(fs, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            if (File.Exists(physicalPath))
            {
                File.Delete(physicalPath);
            }

            return AttachmentCommandResult.Validation("Unable to store attachment.");
        }

        var now = DateTimeOffset.UtcNow;

        var attachment = new Attachment
        {
            TicketId = ticketId,
            FilePath = relativePath,
            UploadedAt = now
        };

        ticket.UpdatedAt = now;

        dbContext.Attachments.Add(attachment);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new AttachmentResponse(
            attachment.Id,
            attachment.TicketId,
            ExtractOriginalFileName(attachment.FilePath),
            attachment.UploadedAt);

        return AttachmentCommandResult.Success(response);
    }

    public async Task<AttachmentDownloadResult> DownloadAsync(
        Guid ticketId,
        Guid attachmentId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default)
    {
        var ticket = await dbContext.Tickets
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == ticketId, cancellationToken);

        if (ticket is null)
        {
            return AttachmentDownloadResult.NotFound("Ticket not found.");
        }

        if (!CanReadTicket(ticket, actorId, actorRole))
        {
            return AttachmentDownloadResult.Forbidden();
        }

        var attachment = await dbContext.Attachments
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == attachmentId && x.TicketId == ticketId, cancellationToken);

        if (attachment is null)
        {
            return AttachmentDownloadResult.NotFound("Attachment not found.");
        }

        var physicalPath = ResolvePhysicalPath(attachment.FilePath);

        if (!File.Exists(physicalPath))
        {
            return AttachmentDownloadResult.NotFound("Attachment file is missing on disk.");
        }

        var fileName = ExtractOriginalFileName(attachment.FilePath);
        var contentType = GuessContentType(fileName);

        return AttachmentDownloadResult.Success(new AttachmentDownloadPayload(
            physicalPath,
            fileName,
            contentType));
    }

    public async Task<AttachmentCommandResult> DeleteAsync(
        Guid ticketId,
        Guid attachmentId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default)
    {
        var ticket = await dbContext.Tickets
            .SingleOrDefaultAsync(x => x.Id == ticketId, cancellationToken);

        if (ticket is null)
        {
            return AttachmentCommandResult.NotFound("Ticket not found.");
        }

        if (!CanReadTicket(ticket, actorId, actorRole))
        {
            return AttachmentCommandResult.Forbidden();
        }

        var attachment = await dbContext.Attachments
            .SingleOrDefaultAsync(x => x.Id == attachmentId && x.TicketId == ticketId, cancellationToken);

        if (attachment is null)
        {
            return AttachmentCommandResult.NotFound("Attachment not found.");
        }

        var response = new AttachmentResponse(
            attachment.Id,
            attachment.TicketId,
            ExtractOriginalFileName(attachment.FilePath),
            attachment.UploadedAt);

        var physicalPath = ResolvePhysicalPath(attachment.FilePath);

        dbContext.Attachments.Remove(attachment);
        ticket.UpdatedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        if (File.Exists(physicalPath))
        {
            File.Delete(physicalPath);
        }

        return AttachmentCommandResult.Success(response);
    }

    private static bool CanReadTicket(Ticket ticket, Guid actorId, UserRole actorRole)
    {
        return actorRole switch
        {
            UserRole.Requester => ticket.RequesterId == actorId,
            UserRole.Agent => true,
            UserRole.Admin => true,
            _ => false
        };
    }

    private static string SanitizeFileName(string fileName)
    {
        var baseName = Path.GetFileName(fileName).Trim();

        if (string.IsNullOrWhiteSpace(baseName))
        {
            return string.Empty;
        }

        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = new string(baseName.Where(c => !invalidChars.Contains(c)).ToArray());
        sanitized = sanitized.Replace(' ', '_');

        return sanitized.Length > 150 ? sanitized[..150] : sanitized;
    }

    private static string BuildRelativePath(Guid ticketId, string sanitizedFileName)
    {
        return $"{ticketId:N}/{Guid.NewGuid():N}_{sanitizedFileName}";
    }

    private string ResolvePhysicalPath(string relativePath)
    {
        var rootPath = ResolveRootPath();
        var combined = Path.GetFullPath(Path.Combine(rootPath, relativePath));
        var rootWithSeparator = rootPath.EndsWith(Path.DirectorySeparatorChar)
            ? rootPath
            : rootPath + Path.DirectorySeparatorChar;

        if (!combined.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Resolved attachment path is outside storage root.");
        }

        return combined;
    }

    private string ResolveRootPath()
    {
        var configured = options.Value.RootPath.Trim();

        if (string.IsNullOrWhiteSpace(configured))
        {
            configured = "storage/attachments";
        }

        var root = Path.IsPathRooted(configured)
            ? configured
            : Path.Combine(Directory.GetCurrentDirectory(), configured);

        var fullRoot = Path.GetFullPath(root);
        Directory.CreateDirectory(fullRoot);

        return fullRoot;
    }

    private static string ExtractOriginalFileName(string storedPath)
    {
        var fileName = Path.GetFileName(storedPath);
        var underscoreIndex = fileName.IndexOf('_');

        if (underscoreIndex < 0 || underscoreIndex >= fileName.Length - 1)
        {
            return fileName;
        }

        return fileName[(underscoreIndex + 1)..];
    }

    private static string GuessContentType(string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();

        return ext switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".bmp" => "image/bmp",
            ".pdf" => "application/pdf",
            ".log" or ".txt" => "text/plain",
            _ => "application/octet-stream"
        };
    }
}
