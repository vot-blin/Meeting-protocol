using System.Text.Json;
using MeetingProtocol.Core.Models;
using MeetingProtocol.Infrastructure.Export;
using MeetingProtocol.Infrastructure.Llm;

namespace MeetingProtocol.Tests;

public class ChunkAnalysisDeserializationTests
{
    // Тот же JSON, что возвращает Ollama по промпту (snake_case)
    private const string SampleJson = """
        {"topics":[{"title":"Бюджет","description":"Обсудили Q1"}],
         "decisions":["Утвердить бюджет"],
         "action_items":[{"description":"Свести отчёт","assignee":"Иван","due_date":"2026-12-20","priority":"high"}]}
        """;

    [Fact]
    public void Deserialize_MatchesLlmSchema()
    {
        var res = JsonSerializer.Deserialize<ChunkAnalysis>(SampleJson);

        Assert.NotNull(res);
        Assert.Single(res!.Topics);
        Assert.Equal("Бюджет", res.Topics[0].Title);
        Assert.Single(res.Decisions);
        Assert.Equal("Утвердить бюджет", res.Decisions[0]);
        var a = Assert.Single(res.ActionItems);
        Assert.Equal("Свести отчёт", a.Description);
        Assert.Equal("Иван", a.Assignee);
        Assert.Equal("2026-12-20", a.DueDate);
        Assert.Equal("high", a.Priority);
    }

    [Fact]
    public void ExtractJson_StripsFencesAndProse()
    {
        var raw = "Вот результат:\n```json\n{\"topics\":[],\"decisions\":[],\"action_items\":[]}\n```\nГотово.";
        var json = OllamaLlmProtocolService.ExtractJson(raw);
        var res = JsonSerializer.Deserialize<ChunkAnalysis>(json);
        Assert.NotNull(res);
        Assert.Empty(res!.Topics);
    }

    [Fact]
    public void ExtractJson_NoBraces_ReturnsOriginal()
    {
        Assert.Equal("нет json", OllamaLlmProtocolService.ExtractJson("нет json"));
    }
}

public class MarkdownExporterTests
{
    [Fact]
    public void Build_EscapesPipeInTableCells()
    {
        var m = new MeetingProtocol.Core.Domain.Meeting
        {
            Title = "Тест",
            ActionItems = { new MeetingProtocol.Core.Domain.ActionItem { Description = "A | B", Assignee = "Ив|ан" } }
        };

        var md = new MarkdownProtocolExporter().Build(m);

        Assert.Contains(@"A \| B", md);
        Assert.Contains(@"Ив\|ан", md);
        // Строка поручения: 5 разделителей таблицы и 2 экранированных '\|' внутри ячеек
        var row = md.Split('\n').First(l => l.Contains("A \\| B"));
        Assert.Equal(7, row.Count(ch => ch == '|'));
        Assert.Equal(2, row.Count(ch => ch == '\\'));
    }

    [Fact]
    public void Build_ContainsAllSections()
    {
        var m = new MeetingProtocol.Core.Domain.Meeting { Title = "Встреча" };
        var md = new MarkdownProtocolExporter().Build(m);
        Assert.Contains("# Протокол встречи: Встреча", md);
        Assert.Contains("## Краткое резюме", md);
        Assert.Contains("## Темы обсуждения", md);
        Assert.Contains("## Принятые решения", md);
        Assert.Contains("## Поручения", md);
    }
}
