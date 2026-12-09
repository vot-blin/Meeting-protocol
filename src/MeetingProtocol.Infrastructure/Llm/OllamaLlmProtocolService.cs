using MeetingProtocol.Core.Interfaces;
using MeetingProtocol.Core.Models;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;

namespace MeetingProtocol.Infrastructure.Llm;

public class OllamaLlmProtocolService : ILlmProtocolService
{
    private readonly HttpClient _http;
    private readonly string _model;

    public OllamaLlmProtocolService(string baseUrl, string model)
    {
        _http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromMinutes(10) };
        _model = model;
    }

    private const string ChunkPrompt = """
        Ты помощник для составления протоколов рабочих встреч.
        Проанализируй фрагмент расшифровки и верни ТОЛЬКО JSON такого вида:
        {"topics":[{"title":"","description":""}],
         "decisions":["..."],
         "action_items":[{"description":"","assignee":null,"due_date":null,"priority":null}]}
        Правила: не выдумывай факты; если данных нет, возвращай пустые массивы;
        assignee и due_date заполняй только если они прямо названы в тексте;
        priority: low, medium, high или null. Пиши на русском языке.
        """;

    public async Task<ChunkAnalysis> AnalyzeChunkAsync(TranscriptChunk chunk, CancellationToken ct)
    {
        for (int attempt = 1; attempt <= 3; attempt++)
        {
            var json = await ChatAsync(ChunkPrompt, chunk.Text, "json", ct);
            try
            {
                var res = JsonSerializer.Deserialize<ChunkAnalysis>(json);
                if (res != null) return res;
            }
            catch (JsonException) { /* повтор запроса */ }
        }
        throw new InvalidOperationException($"LLM не вернул корректный JSON для фрагмента {chunk.Index}");
    }

    public async Task<string> SummarizeAsync(IReadOnlyList<TopicDto> topics,
        IReadOnlyList<string> decisions, CancellationToken ct)
    {
        var input = "Темы:\n" + string.Join("\n", topics.Select(t => $"- {t.Title}: {t.Description}")) +
                    "\nРешения:\n" + string.Join("\n", decisions.Select(d => "- " + d));
        return await ChatAsync(
            "Составь краткое резюме встречи (3-5 предложений) по списку тем и решений. " +
            "Не добавляй фактов, которых нет во входных данных.", input, null, ct);
    }

    private async Task<string> ChatAsync(string system, string user, string? format, CancellationToken ct)
    {
        var body = new Dictionary<string, object?>
        {
            ["model"] = _model,
            ["stream"] = false,
            ["options"] = new { temperature = 0.1 },
            ["messages"] = new[]
            {
                new { role = "system", content = system },
                new { role = "user", content = user }
            }
        };
        if (format != null) body["format"] = format;

        var resp = await _http.PostAsJsonAsync("/api/chat", body, ct);
        resp.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        return doc.RootElement.GetProperty("message").GetProperty("content").GetString() ?? "";
    }
}