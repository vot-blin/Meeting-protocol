using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MeetingProtocol.Core.Domain
{
    public class ProcessingLog
    {
        public long Id { get; set; }
        public Guid MeetingId { get; set; }
        public string Stage { get; set; } = "";
        public string Status { get; set; } = "";
        public string? Message { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
