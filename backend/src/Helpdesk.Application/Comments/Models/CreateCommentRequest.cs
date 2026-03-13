using System.ComponentModel.DataAnnotations;

namespace Helpdesk.Application.Comments.Models;

public sealed class CreateCommentRequest
{
    [Required]
    [MaxLength(4000)]
    public string Message { get; init; } = string.Empty;
}
