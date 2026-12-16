using System.Net.Http.Json;
using System.Text.Json.Serialization;
using ItgHub.Application;
using ItgHub.Domain;
using Microsoft.Extensions.Logging;

namespace ItgHub.Infrastructure;

/// <summary>Calls the Python AI service. Never throws for triage: a down AI must not block tickets.</summary>
public class HttpAiClient : IAiClient
{
    private readonly HttpClient _http;
    private readonly ILogger<HttpAiClient> _log;

    public HttpAiClient(HttpClient http, ILogger<HttpAiClient> log) => (_http, _log) = (http, log);

    private record TriageDto(
        [property: JsonPropertyName("category")] string Category,
        [property: JsonPropertyName("priority")] string Priority,
        [property: JsonPropertyName("summary")] string Summary,
        [property: JsonPropertyName("suggested_team")] string SuggestedTeam);

    private record ChatDto(
        [property: JsonPropertyName("answer")] string Answer,
        [property: JsonPropertyName("sources")] List<SourceDto> Sources,
        [property: JsonPropertyName("provider")] string? Provider = null);

    private record SourceDto(
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("file")] string File);

    public async Task<TriageResult?> TriageAsync(string title, string description, CancellationToken ct)
    {
        try
        {
            var res = await _http.PostAsJsonAsync("/triage", new { title, description }, ct);
            res.EnsureSuccessStatusCode();
            var dto = await res.Content.ReadFromJsonAsync<TriageDto>(cancellationToken: ct);
            if (dto is null) return null;
            if (!Enum.TryParse<TicketCategory>(dto.Category, true, out var category)) category = TicketCategory.Other;
            if (!Enum.TryParse<TicketPriority>(dto.Priority, true, out var priority)) priority = TicketPriority.Medium;
            return new TriageResult(category, priority, dto.Summary, dto.SuggestedTeam);
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "AI triage unavailable; creating ticket without it.");
            return null;
        }
    }

    public async Task<ChatAnswer> ChatAsync(string message, CancellationToken ct)
    {
        try
        {
            var res = await _http.PostAsJsonAsync("/chat", new { message }, ct);
            res.EnsureSuccessStatusCode();
            var dto = await res.Content.ReadFromJsonAsync<ChatDto>(cancellationToken: ct);
            return new ChatAnswer(dto?.Answer ?? "", (dto?.Sources ?? new()).Select(s => new ChatSource(s.Title, s.File)).ToList(), dto?.Provider);
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "AI chat unavailable.");
            return new ChatAnswer("The assistant is unavailable right now. Please create a ticket instead.", Array.Empty<ChatSource>());
        }
    }
}
