using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Helpdesk.Application.AI.Models;
using Helpdesk.Application.Abstractions.AI;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Helpdesk.Infrastructure.AI;

internal sealed class AiAssistantService(
    HelpdeskDbContext dbContext,
    IHttpClientFactory httpClientFactory,
    IOptions<AiServiceOptions> options,
    ILogger<AiAssistantService> logger) : IAiAssistantService
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly AiServiceOptions aiOptions = options.Value;

    public async Task<AiResult<AiClassificationResponse>> ClassifyTicketAsync(
        ClassifyTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        var title = request.Title.Trim();
        var description = request.Description.Trim();

        if (string.IsNullOrWhiteSpace(title))
        {
            return AiResult<AiClassificationResponse>.Validation("Title is required.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            return AiResult<AiClassificationResponse>.Validation("Description is required.");
        }

        var categories = await dbContext.Categories
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => x.Name)
            .ToListAsync(cancellationToken);

        var endpoint = await PostAsync<ClassifyApiRequest, ClassifyApiResponse>(
            "classify",
            new ClassifyApiRequest(title, description, categories),
            cancellationToken);

        if (!endpoint.Succeeded || endpoint.Payload is null)
        {
            return AiResult<AiClassificationResponse>.Success(
                new AiClassificationResponse(
                    false,
                    null,
                    null,
                    Array.Empty<string>(),
                    null,
                    endpoint.Error ?? "AI service is unavailable."));
        }

        var payload = endpoint.Payload;
        var priority = ParsePriority(payload.Priority);
        var tags = (payload.Tags ?? Array.Empty<string>())
            .Select(x => x.Trim())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(10)
            .ToArray();

        return AiResult<AiClassificationResponse>.Success(new AiClassificationResponse(
            payload.Available,
            string.IsNullOrWhiteSpace(payload.Category) ? null : payload.Category.Trim(),
            priority,
            tags,
            payload.Confidence,
            payload.Message));
    }

    public async Task<AiResult<AiDraftReplyResponse>> DraftReplyAsync(
        Guid ticketId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default)
    {
        var ticket = await dbContext.Tickets
            .AsNoTracking()
            .Include(x => x.Comments)
            .ThenInclude(x => x.Author)
            .SingleOrDefaultAsync(x => x.Id == ticketId, cancellationToken);

        if (ticket is null)
        {
            return AiResult<AiDraftReplyResponse>.NotFound("Ticket not found.");
        }

        if (!CanReadTicket(ticket, actorId, actorRole))
        {
            return AiResult<AiDraftReplyResponse>.Forbidden("Operation is not allowed.");
        }

        var conversation = BuildConversation(ticket);
        var endpoint = await PostAsync<DraftReplyApiRequest, DraftReplyApiResponse>(
            "draft-reply",
            new DraftReplyApiRequest(ticket.Title, ticket.Description, conversation),
            cancellationToken);

        if (!endpoint.Succeeded || endpoint.Payload is null)
        {
            return AiResult<AiDraftReplyResponse>.Success(new AiDraftReplyResponse(
                false,
                null,
                null,
                endpoint.Error ?? "AI service is unavailable."));
        }

        var payload = endpoint.Payload;

        return AiResult<AiDraftReplyResponse>.Success(new AiDraftReplyResponse(
            payload.Available,
            string.IsNullOrWhiteSpace(payload.Draft) ? null : payload.Draft.Trim(),
            payload.Confidence,
            payload.Message));
    }

    public async Task<AiResult<AiThreadSummaryResponse>> SummarizeThreadAsync(
        Guid ticketId,
        Guid actorId,
        UserRole actorRole,
        CancellationToken cancellationToken = default)
    {
        var ticket = await dbContext.Tickets
            .AsNoTracking()
            .Include(x => x.Comments)
            .ThenInclude(x => x.Author)
            .SingleOrDefaultAsync(x => x.Id == ticketId, cancellationToken);

        if (ticket is null)
        {
            return AiResult<AiThreadSummaryResponse>.NotFound("Ticket not found.");
        }

        if (!CanReadTicket(ticket, actorId, actorRole))
        {
            return AiResult<AiThreadSummaryResponse>.Forbidden("Operation is not allowed.");
        }

        var conversation = BuildConversation(ticket);
        var endpoint = await PostAsync<SummarizeApiRequest, SummarizeApiResponse>(
            "summarize",
            new SummarizeApiRequest(ticket.Title, conversation),
            cancellationToken);

        if (!endpoint.Succeeded || endpoint.Payload is null)
        {
            return AiResult<AiThreadSummaryResponse>.Success(new AiThreadSummaryResponse(
                false,
                null,
                endpoint.Error ?? "AI service is unavailable."));
        }

        var payload = endpoint.Payload;

        return AiResult<AiThreadSummaryResponse>.Success(new AiThreadSummaryResponse(
            payload.Available,
            string.IsNullOrWhiteSpace(payload.Summary) ? null : payload.Summary.Trim(),
            payload.Message));
    }

    private async Task<EndpointResult<TResponse>> PostAsync<TRequest, TResponse>(
        string endpoint,
        TRequest payload,
        CancellationToken cancellationToken)
    {
        if (!aiOptions.Enabled)
        {
            return EndpointResult<TResponse>.Failure("AI service is disabled.");
        }

        if (string.IsNullOrWhiteSpace(aiOptions.BaseUrl))
        {
            return EndpointResult<TResponse>.Failure("AI service base URL is not configured.");
        }

        try
        {
            var client = httpClientFactory.CreateClient(AiServiceOptions.HttpClientName);

            using var response = await client.PostAsJsonAsync(endpoint, payload, SerializerOptions, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "AI endpoint {Endpoint} returned status code {StatusCode}.",
                    endpoint,
                    (int)response.StatusCode);
                return EndpointResult<TResponse>.Failure("AI service is unavailable.");
            }

            var content = await response.Content.ReadFromJsonAsync<TResponse>(SerializerOptions, cancellationToken);

            if (content is null)
            {
                logger.LogWarning("AI endpoint {Endpoint} returned empty payload.", endpoint);
                return EndpointResult<TResponse>.Failure("AI service returned an empty response.");
            }

            return EndpointResult<TResponse>.Success(content);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("AI endpoint {Endpoint} timed out.", endpoint);
            return EndpointResult<TResponse>.Failure("AI request timed out.");
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "AI endpoint {Endpoint} request failed.", endpoint);
            return EndpointResult<TResponse>.Failure("AI service is unavailable.");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "AI endpoint {Endpoint} failed unexpectedly.", endpoint);
            return EndpointResult<TResponse>.Failure("AI service is unavailable.");
        }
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

    private static TicketPriority? ParsePriority(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return Enum.TryParse<TicketPriority>(value.Trim(), ignoreCase: true, out var priority)
            ? priority
            : null;
    }

    private static IReadOnlyCollection<ThreadMessagePayload> BuildConversation(Ticket ticket)
    {
        var conversation = new List<ThreadMessagePayload>();

        if (!string.IsNullOrWhiteSpace(ticket.Description))
        {
            conversation.Add(new ThreadMessagePayload(
                UserRole.Requester.ToString(),
                ticket.Description.Trim(),
                ticket.CreatedAt));
        }

        foreach (var comment in ticket.Comments.OrderBy(x => x.CreatedAt))
        {
            var message = comment.Message.Trim();

            if (string.IsNullOrWhiteSpace(message))
            {
                continue;
            }

            conversation.Add(new ThreadMessagePayload(
                comment.Author?.Role.ToString() ?? "Unknown",
                message,
                comment.CreatedAt));
        }

        return conversation;
    }

    private sealed record EndpointResult<TPayload>(bool Succeeded, TPayload? Payload, string? Error)
    {
        public static EndpointResult<TPayload> Success(TPayload payload) =>
            new(true, payload, null);

        public static EndpointResult<TPayload> Failure(string error) =>
            new(false, default, error);
    }

    private sealed record ClassifyApiRequest(
        string Title,
        string Description,
        IReadOnlyCollection<string> Categories);

    private sealed record ClassifyApiResponse(
        bool Available,
        string? Category,
        string? Priority,
        IReadOnlyCollection<string>? Tags,
        double? Confidence,
        string? Message);

    private sealed record DraftReplyApiRequest(
        string TicketTitle,
        string TicketDescription,
        IReadOnlyCollection<ThreadMessagePayload> Conversation);

    private sealed record DraftReplyApiResponse(
        bool Available,
        string? Draft,
        double? Confidence,
        string? Message);

    private sealed record SummarizeApiRequest(
        string TicketTitle,
        IReadOnlyCollection<ThreadMessagePayload> Conversation);

    private sealed record SummarizeApiResponse(
        bool Available,
        string? Summary,
        string? Message);

    private sealed record ThreadMessagePayload(
        string AuthorRole,
        string Message,
        DateTimeOffset CreatedAt);
}
