using System.ComponentModel.DataAnnotations;

namespace Helpdesk.Application.Admin.Models;

public sealed class CreateCategoryRequest
{
    [Required]
    [MaxLength(100)]
    public string Name { get; init; } = string.Empty;
}
