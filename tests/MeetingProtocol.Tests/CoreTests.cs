using MeetingProtocol.Core.Application;
using MeetingProtocol.Core.Domain;
using MeetingProtocol.Core.Models;

namespace MeetingProtocol.Tests;

public class TranscriptChunkerTests
{
    private static List<TranscriptSegment> Segs(params (string text, double start, double end)[] items) =>
        items.Select((x, i) => new TranscriptSegment
        { SegmentIndex = i, Text = x.text, StartTime = x.start, EndTime = x.end }).ToList();

    [Fact]
    public void Split_Empty_ReturnsEmpty()
    {
        Assert.Empty(new TranscriptChunker().Split(new List<TranscriptSegment>()));
    }

    [Fact]
    public void Split_ShortInput_OneChunk()
    {
        var chunks = new TranscriptChunker().Split(Segs(("привет", 0, 1), ("мир", 1, 2)));
        var chunk = Assert.Single(chunks);
        Assert.Contains("привет", chunk.Text);
        Assert.Contains("мир", chunk.Text);
        Assert.Equal(0, chunk.Start);
        Assert.Equal(2, chunk.End);
    }

    [Fact]
    public void Split_LongInput_ProducesMultipleChunksWithIndices()
    {
        var longText = new string('а', 3000);
        var segments = Segs(
            (longText, 0, 10), (longText, 10, 20), (longText, 20, 30), (longText, 30, 40));
        var chunks = new TranscriptChunker().Split(segments, maxChars: 6000, overlap: 0);

        Assert.True(chunks.Count >= 2);
        // Индексы идут по порядку без пропусков
        Assert.Equal(Enumerable.Range(0, chunks.Count), chunks.Select(c => c.Index));
        // Границы времени монотонны
        Assert.All(chunks, c => Assert.True(c.Start <= c.End));
    }

    [Fact]
    public void Split_Overlap_RepeatsLastSegments()
    {
        var longText = new string('б', 3000);
        var segments = Segs(
            (longText, 0, 10), (longText, 10, 20), (longText, 20, 30), (longText, 30, 40));
        var noOverlap = new TranscriptChunker().Split(segments, maxChars: 6000, overlap: 0);
        var withOverlap = new TranscriptChunker().Split(segments, maxChars: 6000, overlap: 1);

        // С перекрытием суммарный текст больше (часть сегментов попадает в два чанка)
        Assert.True(withOverlap.Sum(c => c.Text.Length) > noOverlap.Sum(c => c.Text.Length));
    }
}

public class DeduplicateTests
{
    [Fact]
    public void Deduplicate_RemovesCaseAndPunctuationInsensitiveDuplicates()
    {
        var m = new Meeting
        {
            Topics =
            {
                new ProtocolTopic { Title = "Бюджет!", Description = "A" },
                new ProtocolTopic { Title = " бюджет", Description = "B" },
                new ProtocolTopic { Title = "Реклама", Description = "C" }
            },
            Decisions =
            {
                new ProtocolDecision { Content = "Утвердить бюджет." },
                new ProtocolDecision { Content = "утвердить бюджет" }
            },
            ActionItems =
            {
                new ActionItem { Description = "Подготовить отчёт" },
                new ActionItem { Description = "Подготовить отчёт!" }
            }
        };

        MeetingProcessingService.Deduplicate(m);

        Assert.Equal(2, m.Topics.Count);
        Assert.Single(m.Decisions);
        Assert.Single(m.ActionItems);
        // Остаётся первое вхождение
        Assert.Equal("A", m.Topics.First(t => t.Title.Contains("юджет")).Description);
    }
}
