using System.ComponentModel.DataAnnotations;

namespace Helpdesk.Application.Admin.Models;

public sealed class UpdateSlaSettingRequest
{
    [Range(1, 10080)]
    public int FirstResponseTargetMinutes { get; init; }

    [Range(1, 525600)]
    public int ResolutionTargetMinutes { get; init; }
}
