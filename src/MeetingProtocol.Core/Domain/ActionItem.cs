using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MeetingProtocol.Core.Domain
{
    public class ActionItem
    {
        public long Id { get; set; }
        public Guid MeetingId { get; set; }
        public string Description { get; set; } = "";
        public string? Assignee { get; set; }
        public string? DueDate { get; set; }
        public string? Priority { get; set; }
        public double SourceStartTime { get; set; }
        public double SourceEndTime { get; set; }
    }
}
