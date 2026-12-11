using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json.Serialization;

namespace MeetingProtocol.Core.Models
{
    public class ChunkAnalysis
    {
        [JsonPropertyName("topics")]
        public List<TopicDto> Topics { get; set; } = new();

        [JsonPropertyName("decisions")]
        public List<string> Decisions { get; set; } = new();

        [JsonPropertyName("action_items")]
        public List<ActionItemDto> ActionItems { get; set; } = new();
    }

    public class TopicDto
    {
        [JsonPropertyName("title")]
        public string Title { get; set; } = "";

        [JsonPropertyName("description")]
        public string Description { get; set; } = "";
    }

    public class ActionItemDto
    {
        [JsonPropertyName("description")]
        public string Description { get; set; } = "";

        [JsonPropertyName("assignee")]
        public string? Assignee { get; set; }

        [JsonPropertyName("due_date")]
        public string? DueDate { get; set; }

        [JsonPropertyName("priority")]
        public string? Priority { get; set; }
    }

    public class TranscriptChunk
    {
        public TranscriptChunk(int index, string text, double start, double end)
            => (Index, Text, Start, End) = (index, text, start, end);

        public int Index { get; }
        public string Text { get; }
        /// <summary>Начало фрагмента в секундах.</summary>
        public double Start { get; }
        /// <summary>Конец фрагмента в секундах.</summary>
        public double End { get; }
    }
}
