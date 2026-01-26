using System.Text;
using Zumlo.Gateway.Enums;

namespace Zumlo.Gateway.Models
{
    public class SessionState
    {
        public string Id { get; set; } = string.Empty;
        public SessionStatus Status { get; set; } = SessionStatus.Created;
        public DateTime StartTime { get; set; } = DateTime.UtcNow;

        public List<byte> AudioBuffer { get; set; } = new List<byte>();
        public StringBuilder Transcript { get; set; } = new StringBuilder();
        public SessionSummary? Summary { get; set; }
        public const int MaxBufferSize = 1024 * 1024 * 5; // 5 MB
    }
}