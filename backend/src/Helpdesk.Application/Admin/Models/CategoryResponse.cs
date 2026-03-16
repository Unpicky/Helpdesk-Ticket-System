namespace Helpdesk.Application.Admin.Models;

public sealed record CategoryResponse(
    Guid Id,
    string Name,
    DateTimeOffset CreatedAt);
