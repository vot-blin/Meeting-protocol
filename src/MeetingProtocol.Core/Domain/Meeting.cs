using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MeetingProtocol.Core.Domain
{
    public class Meeting
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Title { get; set; } = "";
        public string SourceFilePath { get; set; } = "";
        public string? AudioFilePath { get; set; }
        public string Language { get; set; } = "ru";
        public MeetingStatus Status { get; set; } = MeetingStatus.Uploaded;
        public string? Summary { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;


        public List<TranscriptSegment> Segments { get; set; } = new();
        public List<ProtocolTopic> Topics { get; set; } = new();    
        public List<ProtocolDecision> Decisions { get; set; } = new(); 
        public List<ActionItem> ActionItems { get; set; } = new();
        public List<ProcessingLog> Logs { get; set; } = new();
    }
}
