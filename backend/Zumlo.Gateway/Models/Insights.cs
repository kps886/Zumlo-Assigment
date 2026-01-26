using System.Text.Json.Serialization;

namespace Zumlo.Gateway.Models
{
    public class DeviceSignal
    {
        public string Type { get; set; } = string.Empty;
        public double Value { get; set; }
        public string Unit { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    public class MoodSignal
    {
        public string Mood { get; set; } = string.Empty;
        public string Note { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    public class DailyInsight
    {
        public DateTime Date { get; set; }
        public string Summary { get; set; } = string.Empty;
        public string RecommendedAction { get; set; } = string.Empty;
        public List<DeviceSignal> DeviceSignals { get; set; } = new();
        public List<MoodSignal> MoodSignals { get; set; } = new();
        public int ChatSessionCount { get; set; }
        public List<SessionSummary> ChatSignals { get; set; } = new();
    }
}