using System.ComponentModel.DataAnnotations;
using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Admin.Models;

public sealed class UpdateUserRoleRequest
{
    [Required]
    public UserRole Role { get; init; }
}
