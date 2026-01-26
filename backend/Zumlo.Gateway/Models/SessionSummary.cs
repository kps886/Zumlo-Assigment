using MongoDB.Bson.Serialization.Attributes;

namespace Zumlo.Gateway.Models
{
    public class SessionSummary
    {
        [BsonId]
        public string SessionId { get; set; } = string.Empty;
        public List<TranscriptSegment> Segments { get; set; } = new();
        public List<string> Themes { get; set; } = new();
        public List<string> MicroActions { get; set; } = new();
        public DateTime GeneratedAt { get; set; }
    }
}