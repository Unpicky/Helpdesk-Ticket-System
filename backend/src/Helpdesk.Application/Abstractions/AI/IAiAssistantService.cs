using Helpdesk.Application.AI.Models;
using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Abstractions.AI;

public interface IAiAssistantService
{
    Task<AiResult<AiClassificationResponse>> ClassifyTicketAsync(
        ClassifyTicketRequest request,
        CancellationToken cancellationToken = default);

    Task<AiResult<AiDraftReplyResponse>> DraftReplyAsync(
        Guid ticketId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default);

    Task<AiResult<AiThreadSummaryResponse>> SummarizeThreadAsync(
        Guid ticketId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default);
}
