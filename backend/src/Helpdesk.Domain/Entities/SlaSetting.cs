using Helpdesk.Domain.Enums;

namespace Helpdesk.Domain.Entities;

public sealed class SlaSetting
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public TicketPriority Priority { get; set; }
    public int FirstResponseTargetMinutes { get; set; }
    public int ResolutionTargetMinutes { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
