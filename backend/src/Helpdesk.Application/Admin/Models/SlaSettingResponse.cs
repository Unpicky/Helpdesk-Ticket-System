using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Admin.Models;

public sealed record SlaSettingResponse(
    Guid Id,
    TicketPriority Priority,
    int FirstResponseTargetMinutes,
    int ResolutionTargetMinutes,
    DateTimeOffset UpdatedAt);
