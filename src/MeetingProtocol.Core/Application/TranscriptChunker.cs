using System.Globalization;
using System.Text;
using MeetingProtocol.Core.Domain;
using MeetingProtocol.Core.Models;

namespace MeetingProtocol.Core.Application;

public class TranscriptChunker
{
    public List<TranscriptChunk> Split(IReadOnlyList<TranscriptSegment> segments,
        int maxChars = 6000, int overlap = 2)
    {
        var chunks = new List<TranscriptChunk>();
        int i = 0; // индекс первого "нового" сегмента текущего чанка
        while (i < segments.Count)
        {
            // Перекрытие: повторяем последние `overlap` сегментов предыдущего чанка
            int repeatStart = chunks.Count > 0 ? Math.Max(i - overlap, 0) : i;
            var sb = new StringBuilder();
            for (int k = repeatStart; k < i; k++)
                sb.AppendLine(segments[k].Text.Trim());

            int j = i;
            while (j < segments.Count && (sb.Length + segments[j].Text.Length < maxChars || j == i))
            {
                sb.AppendLine(segments[j].Text.Trim());
                j++;
            }
            chunks.Add(new TranscriptChunk(chunks.Count, sb.ToString(),
                segments[repeatStart].StartTime, segments[j - 1].EndTime));
            if (j >= segments.Count) break;
            i = j; // каждый новый сегмент попадает ровно в один чанк как "новый",
                   // и дополнительно в следующий чанк как перекрытие
        }
        return chunks;
    }
}