using Zumlo.Gateway.Models;

namespace Zumlo.Gateway.Services
{
    public class InsightsService
    {
        private readonly Dictionary<string, List<SessionSummary>> _chatData = new();
        private readonly Dictionary<string, List<DeviceSignal>> _deviceData = new();
        private readonly Dictionary<string, List<MoodSignal>> _moodData = new();
        private string GetKey(DateTime date) => date.ToString("yyyy-MM-dd");

        public void AddDeviceSignal(DeviceSignal signal)
        {
            string key = GetKey(signal.Timestamp);
            if (!_deviceData.ContainsKey(key)) _deviceData[key] = new List<DeviceSignal>();
            _deviceData[key].Add(signal);
        }

        public void AddMoodSignal(MoodSignal signal)
        {
            string key = GetKey(signal.Timestamp);
            if (!_moodData.ContainsKey(key)) _moodData[key] = new List<MoodSignal>();
            _moodData[key].Add(signal);
        }

        public void AddChatSummary(SessionSummary summary)
        {
            string key = GetKey(summary.GeneratedAt);
            if (!_chatData.ContainsKey(key)) _chatData[key] = new List<SessionSummary>();
            _chatData[key].Add(summary);
        }

        public DailyInsight GenerateInsight(DateTime date)
        {
            string key = GetKey(date);
            List<DeviceSignal> devices = _deviceData.ContainsKey(key) ? _deviceData[key] : new();
            List<MoodSignal> moods = _moodData.ContainsKey(key) ? _moodData[key] : new();
            List<SessionSummary> chats = _chatData.ContainsKey(key) ? _chatData[key] : new();
            DailyInsight result = new DailyInsight 
            { 
                Date = date,
                DeviceSignals = devices,
                MoodSignals = moods,
                ChatSignals = chats
            };
            if (devices.Count == 0 && moods.Count == 0 && chats.Count == 0)
                return result;
            result.ChatSessionCount = chats.Count;

            double totalSleep = result.DeviceSignals
                .Where(s => s.Type.Equals("Sleep", StringComparison.OrdinalIgnoreCase))
                .Sum(s => s.Value); 
            
            bool isNegativeMood = result.MoodSignals.Any(m => m.Mood.Equals("Negative", StringComparison.OrdinalIgnoreCase));
            bool isPositiveMood = result.MoodSignals.Any(m => m.Mood.Equals("Positive", StringComparison.OrdinalIgnoreCase));
            bool hasDeepReflection = chats.Any(c => c.Themes.Contains("Deep Reflection"));

            if (totalSleep < 6 && isNegativeMood)
            {
                result.Summary = "It looks like you're running low on rest, which might be affecting your mood.";
                result.RecommendedAction = "Try a 10-minute non-sleep deep rest (NSDR) session.";
            }
            else if (hasDeepReflection) 
            {
                result.Summary = "You've been doing some deep thinking today.";
                result.RecommendedAction = "Review your transcript and journal one key takeaway.";
            }
            else if (isPositiveMood && totalSleep >= 7)
            {
                result.Summary = "You're well-rested and feeling great!";
                result.RecommendedAction = "Use this energy to tackle a difficult task.";
            }
            else if (totalSleep < 5)
            {
                result.Summary = "Significant sleep deficit detected.";
                result.RecommendedAction = "Focus on recovery. Avoid heavy physical exertion.";
            }
            else
            {
                result.Summary = "Your signals are balanced today.";
                result.RecommendedAction = "Maintain your current routine.";
            }

            return result;
        }
    }
}