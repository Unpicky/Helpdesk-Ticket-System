namespace Helpdesk.Infrastructure.AI;

public sealed class AiServiceOptions
{
    public const string SectionName = "AiService";
    public const string HttpClientName = "AiServiceHttpClient";

    public bool Enabled { get; init; } = true;
    public string BaseUrl { get; init; } = "http://localhost:8000";
    public int TimeoutSeconds { get; init; } = 20;
}
