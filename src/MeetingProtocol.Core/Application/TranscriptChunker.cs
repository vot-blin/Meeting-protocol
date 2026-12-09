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
        int i = 0;
        while (i < segments.Count)
        {
            var sb = new StringBuilder();
            int j = i;
            while (j < segments.Count && (sb.Length + segments[j].Text.Length < maxChars || j == i))
            {
                sb.AppendLine(segments[j].Text.Trim());
                j++;
            }
            chunks.Add(new TranscriptChunk(chunks.Count, sb.ToString(),
                segments[i].StartTime, segments[j - 1].EndTime));
            if (j >= segments.Count) break;
            i = Math.Max(j - overlap, i + 1);
        }
        return chunks;
    }
}