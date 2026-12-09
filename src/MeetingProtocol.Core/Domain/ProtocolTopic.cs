using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MeetingProtocol.Core.Domain
{
    public class ProtocolTopic
    {
        public long Id { get; set; }
        public Guid MeetingId { get; set; }
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public double StartTime { get; set; }
        public double EndTime { get; set; }
    }
}
