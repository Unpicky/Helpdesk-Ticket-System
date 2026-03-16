using System.ComponentModel.DataAnnotations;

namespace Helpdesk.Application.AI.Models;

public sealed class ClassifyTicketRequest
{
    [Required]
    [MaxLength(200)]
    public string Title { get; init; } = string.Empty;

    [Required]
    [MaxLength(4000)]
    public string Description { get; init; } = string.Empty;
}
