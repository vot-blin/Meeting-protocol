using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MeetingProtocol.Core.Domain
{
    public enum MeetingStatus
    {
        Uploaded, AudioExtracted, Transcribed, ProtocolReady, Failed
    }
}
