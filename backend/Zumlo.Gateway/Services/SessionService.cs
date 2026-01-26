using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using MongoDB.Driver;
using Zumlo.Gateway.Enums;
using Zumlo.Gateway.Models;

namespace Zumlo.Gateway.Services
{
    public class SessionService
    {
        private readonly IMongoCollection<SessionSummary> _summaryCollection;
        private readonly ConcurrentDictionary<string, SessionState> _sessions = new();

        public SessionService(IMongoDatabase database)
        {
            _summaryCollection = database.GetCollection<SessionSummary>("sessions");
        }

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

        public void UpdateStatus(string sessionId, SessionStatus newStatus)
        {
            if (_sessions.TryGetValue(sessionId, out var session))
            {
                session.Status = newStatus;
            }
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

        public async Task PersistSessionAsync(string sessionId)
        {
            if (_sessions.TryGetValue(sessionId, out var session))
            {
                if (session.Summary != null)
                {
                    var filter = Builders<SessionSummary>.Filter.Eq(s => s.SessionId, sessionId);
                    
                    await _summaryCollection.ReplaceOneAsync(
                        filter, 
                        session.Summary, 
                        new ReplaceOptions { IsUpsert = true }
                    );
                }
            }
        }

        public async Task<SessionSummary?> LoadSummaryAsync(string sessionId)
        {
            if (_sessions.TryGetValue(sessionId, out var session) && session.Summary != null)
            {
                return session.Summary;
            }

            var filter = Builders<SessionSummary>.Filter.Eq(s => s.SessionId, sessionId);
            return await _summaryCollection.Find(filter).FirstOrDefaultAsync();
        }
    }
}