using System.Collections.Concurrent;
using System.Text;

namespace Zumlo.Gateway.Services
{
    public class SessionState
    {
        public string Id { get; set; } = string.Empty;
        public DateTime StartTime { get; set; } = DateTime.UtcNow;

        public List<byte> AudioBuffer { get; set; } = new List<byte>();
        public StringBuilder Transcript { get; set; } = new StringBuilder();
        public SessionSummary? Summary { get; set; }
        public const int MaxBufferSize = 1024 * 1024 * 5; // 5 MB
    }

    public class SessionSummary
    {
        public string SessionId { get; set; } = string.Empty;
        public string FullTranscript { get; set; } = string.Empty;
        public List<string> Themes { get; set; } = new();
        public List<string> MicroActions { get; set; } = new();
        public DateTime GeneratedAt { get; set; }
    }

    public class SessionService
    {
        private readonly ConcurrentDictionary<string, SessionState> _sessions = new();

        public SessionState CreateSession(string sessionId)
        {
            SessionState session = new SessionState { Id = sessionId };
            _sessions.TryAdd(sessionId, session);
            return session;
        }

        public SessionState? GetSession(string sessionId)
        {
            _sessions.TryGetValue(sessionId, out SessionState? session);
            return session;
        }

        public bool AppendAudio(string sessionId, byte[] data)
        {
            if (_sessions.TryGetValue(sessionId, out SessionState? session))
            {
                if (session.AudioBuffer.Count + data.Length > SessionState.MaxBufferSize)
                {
                    return false;
                }

                lock (session.AudioBuffer)
                {
                    session.AudioBuffer.AddRange(data);
                }
                return true;
            }
            return false;
        }

        public void AppendTranscript(string sessionId, string text)
        {
            if (_sessions.TryGetValue(sessionId, out SessionState? session))
            {
                session.Transcript.Append(text);
            }
        }

        public SessionSummary? GenerateSummary(string sessionId)
        {
            if (!_sessions.TryGetValue(sessionId, out SessionState? session))
            {
                return null;
            }

            SessionSummary summary = new SessionSummary
            {
                SessionId = sessionId,
                FullTranscript = session.Transcript.ToString(),
                GeneratedAt = DateTime.UtcNow,
                Themes = new List<string>
                {
                    "Work-Life Balance",
                    "Daily Routine",
                    "Stress Management"
                },
                        MicroActions = new List<string>
                {
                    "Take a 5-minute breathing break.",
                    "Write down 3 things you are grateful for."
                }
            };
            session.Summary = summary;
            return summary;
        }
    }
}