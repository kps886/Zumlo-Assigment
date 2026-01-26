using System.Text;
using Zumlo.Gateway.Enums;

namespace Zumlo.Gateway.Models
{
    public class SessionState
    {
        
        public List<TranscriptSegment> TranscriptSegments { get; set; } = new();
        public string Id { get; set; } = string.Empty;
        public SessionStatus Status { get; set; } = SessionStatus.Created;
        public DateTime StartTime { get; set; } = DateTime.UtcNow;

        public List<byte> AudioBuffer { get; set; } = new List<byte>();
        public StringBuilder Transcript { get; set; } = new StringBuilder();
        public SessionSummary? Summary { get; set; }
        public int NextExpectedChunkIndex { get; set; } = 0;
    }
}