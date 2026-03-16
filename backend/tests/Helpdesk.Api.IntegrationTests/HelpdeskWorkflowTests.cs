using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Helpdesk.Api.IntegrationTests.Infrastructure;

namespace Helpdesk.Api.IntegrationTests;

public sealed class HelpdeskWorkflowTests
{
    private const string DefaultPassword = "StrongPass123!";
    private const string AdminEmail = "admin@helpdesk.local";
    private const string AdminPassword = "Admin123!";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    [Fact]
    public async Task Register_And_Login_ReturnsToken()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        var email = CreateUniqueEmail("requester");

        using var registerResponse = await SendJsonAsync(
            client,
            HttpMethod.Post,
            "/api/auth/register",
            new { email, password = DefaultPassword });

        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);
        var registerJson = await ReadAsObjectAsync(registerResponse);
        var registerId = GetUserId(registerJson);
        Assert.Equal(email, GetString(registerJson, "email"));
        Assert.Equal("Requester", GetString(registerJson, "role"));
        Assert.False(string.IsNullOrWhiteSpace(GetString(registerJson, "accessToken")));

        using var loginResponse = await SendJsonAsync(
            client,
            HttpMethod.Post,
            "/api/auth/login",
            new { email, password = DefaultPassword });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var loginJson = await ReadAsObjectAsync(loginResponse);
        Assert.Equal(registerId, GetUserId(loginJson));
        Assert.False(string.IsNullOrWhiteSpace(GetString(loginJson, "accessToken")));
    }

    [Fact]
    public async Task Requester_Can_Create_Ticket()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        var requester = await RegisterRequesterAsync(client, CreateUniqueEmail("requester"));
        var categoryId = await GetFirstCategoryIdAsync(client, requester.AccessToken);

        using var createResponse = await SendJsonAsync(
            client,
            HttpMethod.Post,
            "/api/tickets",
            new
            {
                title = "VPN access issue",
                description = "Unable to connect to corporate VPN from home.",
                categoryId,
                priority = "High"
            },
            requester.AccessToken);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var ticketJson = await ReadAsObjectAsync(createResponse);

        Assert.Equal("VPN access issue", GetString(ticketJson, "title"));
        Assert.Equal("High", GetString(ticketJson, "priority"));
        Assert.Equal("New", GetString(ticketJson, "status"));
        Assert.Equal(requester.Id, GetGuid(ticketJson, "requesterId"));
        Assert.Equal(categoryId, GetGuid(ticketJson, "categoryId"));
    }

    [Fact]
    public async Task Agent_Can_Assign_Ticket()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        var requester = await RegisterRequesterAsync(client, CreateUniqueEmail("requester"));
        var agentCandidateEmail = CreateUniqueEmail("agent");
        var agentCandidate = await RegisterRequesterAsync(client, agentCandidateEmail);
        var admin = await LoginAsync(client, AdminEmail, AdminPassword);

        using var promoteResponse = await SendJsonAsync(
            client,
            HttpMethod.Put,
            $"/api/admin/users/{agentCandidate.Id}/role",
            new { role = "Agent" },
            admin.AccessToken);

        Assert.Equal(HttpStatusCode.OK, promoteResponse.StatusCode);
        var promotedJson = await ReadAsObjectAsync(promoteResponse);
        Assert.Equal("Agent", GetString(promotedJson, "role"));

        var agent = await LoginAsync(client, agentCandidateEmail, DefaultPassword);
        Assert.Equal("Agent", agent.Role);

        var categoryId = await GetFirstCategoryIdAsync(client, requester.AccessToken);
        var ticketId = await CreateTicketAsync(client, requester.AccessToken, categoryId);

        using var assignResponse = await SendJsonAsync(
            client,
            HttpMethod.Put,
            $"/api/tickets/{ticketId}/assign",
            new { assignedAgentId = agent.Id },
            agent.AccessToken);

        Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);
        var assignedJson = await ReadAsObjectAsync(assignResponse);
        Assert.Equal(agent.Id, GetGuid(assignedJson, "assignedAgentId"));
    }

    [Fact]
    public async Task Agent_Can_Post_Comment()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        var requester = await RegisterRequesterAsync(client, CreateUniqueEmail("requester"));
        var agent = await PromoteRequesterToAgentAsync(client, CreateUniqueEmail("agent"));
        var categoryId = await GetFirstCategoryIdAsync(client, requester.AccessToken);
        var ticketId = await CreateTicketAsync(client, requester.AccessToken, categoryId);

        using var addCommentResponse = await SendJsonAsync(
            client,
            HttpMethod.Post,
            $"/api/tickets/{ticketId}/comments",
            new { message = "I am checking this issue now." },
            agent.AccessToken);

        Assert.Equal(HttpStatusCode.OK, addCommentResponse.StatusCode);
        var commentJson = await ReadAsObjectAsync(addCommentResponse);
        var commentId = GetGuid(commentJson, "id");

        Assert.Equal(ticketId, GetGuid(commentJson, "ticketId"));
        Assert.Equal(agent.Id, GetGuid(commentJson, "authorId"));
        Assert.Equal("Agent", GetString(commentJson, "authorRole"));
        Assert.Equal("I am checking this issue now.", GetString(commentJson, "message"));

        using var getCommentsResponse = await SendAsync(
            client,
            HttpMethod.Get,
            $"/api/tickets/{ticketId}/comments",
            accessToken: requester.AccessToken);

        Assert.Equal(HttpStatusCode.OK, getCommentsResponse.StatusCode);
        var comments = await ReadAsArrayAsync(getCommentsResponse);

        Assert.Contains(comments, item =>
        {
            var comment = item as JsonObject;
            return comment is not null && GetGuid(comment, "id") == commentId;
        });
    }

    [Fact]
    public async Task Ai_Classify_Returns_Unavailable_When_Service_Down()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        var requester = await RegisterRequesterAsync(client, CreateUniqueEmail("requester"));

        using var classifyResponse = await SendJsonAsync(
            client,
            HttpMethod.Post,
            "/api/ai/classify",
            new
            {
                title = "Printer error code E-451",
                description = "Office printer fails and displays E-451 error."
            },
            requester.AccessToken);

        Assert.Equal(HttpStatusCode.OK, classifyResponse.StatusCode);
        var aiResultJson = await ReadAsObjectAsync(classifyResponse);
        Assert.False(GetBoolean(aiResultJson, "available"));
        Assert.False(string.IsNullOrWhiteSpace(GetString(aiResultJson, "message")));
    }

    private static async Task<(Guid Id, string Role, string AccessToken)> RegisterRequesterAsync(HttpClient client, string email)
    {
        using var response = await SendJsonAsync(
            client,
            HttpMethod.Post,
            "/api/auth/register",
            new { email, password = DefaultPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await ReadAsObjectAsync(response);

        return (
            GetUserId(user),
            GetString(user, "role"),
            GetString(user, "accessToken"));
    }

    private static async Task<(Guid Id, string Role, string AccessToken)> LoginAsync(HttpClient client, string email, string password)
    {
        using var response = await SendJsonAsync(
            client,
            HttpMethod.Post,
            "/api/auth/login",
            new { email, password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await ReadAsObjectAsync(response);

        return (
            GetUserId(user),
            GetString(user, "role"),
            GetString(user, "accessToken"));
    }

    private static async Task<(Guid Id, string Role, string AccessToken)> PromoteRequesterToAgentAsync(HttpClient client, string email)
    {
        var requester = await RegisterRequesterAsync(client, email);
        var admin = await LoginAsync(client, AdminEmail, AdminPassword);

        using var promoteResponse = await SendJsonAsync(
            client,
            HttpMethod.Put,
            $"/api/admin/users/{requester.Id}/role",
            new { role = "Agent" },
            admin.AccessToken);

        Assert.Equal(HttpStatusCode.OK, promoteResponse.StatusCode);
        return await LoginAsync(client, email, DefaultPassword);
    }

    private static async Task<Guid> GetFirstCategoryIdAsync(HttpClient client, string accessToken)
    {
        using var response = await SendAsync(client, HttpMethod.Get, "/api/tickets/categories", accessToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var categories = await ReadAsArrayAsync(response);
        Assert.NotEmpty(categories);

        var first = categories[0] as JsonObject;
        Assert.NotNull(first);
        return GetGuid(first!, "id");
    }

    private static async Task<Guid> CreateTicketAsync(HttpClient client, string accessToken, Guid categoryId)
    {
        using var response = await SendJsonAsync(
            client,
            HttpMethod.Post,
            "/api/tickets",
            new
            {
                title = "Cannot access internal portal",
                description = "Portal login fails with a timeout.",
                categoryId,
                priority = "Medium"
            },
            accessToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var ticket = await ReadAsObjectAsync(response);
        return GetGuid(ticket, "id");
    }

    private static async Task<HttpResponseMessage> SendJsonAsync(
        HttpClient client,
        HttpMethod method,
        string url,
        object payload,
        string? accessToken = null)
    {
        using var request = new HttpRequestMessage(method, url);
        request.Content = JsonContent.Create(payload);

        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return await client.SendAsync(request);
    }

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        HttpMethod method,
        string url,
        string? accessToken = null)
    {
        using var request = new HttpRequestMessage(method, url);

        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return await client.SendAsync(request);
    }

    private static async Task<JsonObject> ReadAsObjectAsync(HttpResponseMessage response)
    {
        var payload = await response.Content.ReadFromJsonAsync<JsonNode>(JsonOptions);
        var obj = payload as JsonObject;
        Assert.NotNull(obj);
        return obj!;
    }

    private static async Task<JsonArray> ReadAsArrayAsync(HttpResponseMessage response)
    {
        var payload = await response.Content.ReadFromJsonAsync<JsonNode>(JsonOptions);
        var array = payload as JsonArray;
        Assert.NotNull(array);
        return array!;
    }

    private static string GetString(JsonObject source, string propertyName)
    {
        if (!TryGetPropertyValueIgnoreCase(source, propertyName, out var valueNode) || valueNode is null)
        {
            throw new InvalidOperationException($"Missing '{propertyName}' in response.");
        }

        return valueNode.GetValue<string>();
    }

    private static bool GetBoolean(JsonObject source, string propertyName)
    {
        if (!TryGetPropertyValueIgnoreCase(source, propertyName, out var valueNode) || valueNode is null)
        {
            throw new InvalidOperationException($"Missing '{propertyName}' in response.");
        }

        return valueNode.GetValue<bool>();
    }

    private static Guid GetGuid(JsonObject source, string propertyName)
    {
        var raw = GetString(source, propertyName);

        if (!Guid.TryParse(raw, out var guid))
        {
            throw new InvalidOperationException($"'{propertyName}' is not a valid GUID.");
        }

        return guid;
    }

    private static Guid GetUserId(JsonObject source)
    {
        if (TryGetPropertyValueIgnoreCase(source, "userId", out _))
        {
            return GetGuid(source, "userId");
        }

        return GetGuid(source, "id");
    }

    private static bool TryGetPropertyValueIgnoreCase(
        JsonObject source,
        string propertyName,
        out JsonNode? value)
    {
        if (source.TryGetPropertyValue(propertyName, out value))
        {
            return true;
        }

        foreach (var entry in source)
        {
            if (string.Equals(entry.Key, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                value = entry.Value;
                return true;
            }
        }

        value = null;
        return false;
    }

    private static string CreateUniqueEmail(string prefix)
    {
        return $"{prefix}-{Guid.NewGuid():N}@helpdesk.local";
    }
}
