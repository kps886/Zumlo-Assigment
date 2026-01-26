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
        private const int MaxChunkSizeBytes = 1024 * 512; // 512KB per chunk limit
        private const int MaxTotalBufferSize = 1024 * 1024 * 10; // 10MB per session limit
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

        public AudioAppendResult AppendAudio(string sessionId, byte[] data, int chunkIndex)
        {
            if (!_sessions.TryGetValue(sessionId, out SessionState? session))
            {
                return AudioAppendResult.SessionNotFound;
            }
            if (data.Length > MaxChunkSizeBytes)
            {
                return AudioAppendResult.ChunkTooLarge;
            }
            if (session.AudioBuffer.Count + data.Length > MaxTotalBufferSize)
            {
                return AudioAppendResult.BufferFull;
            }
            if (chunkIndex != session.NextExpectedChunkIndex)
            {
                return AudioAppendResult.SequenceError;
            }
            session.AudioBuffer.AddRange(data);
            session.NextExpectedChunkIndex++;

            return AudioAppendResult.Success;
        }

        public void UpdateStatus(string sessionId, SessionStatus newStatus)
        {
            if (_sessions.TryGetValue(sessionId, out SessionState? session))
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

        public void GenerateSummary(string sessionId)
        {
            if (!_sessions.TryGetValue(sessionId, out SessionState? session)) return;

            List<string> themes = new List<string>();
            List<string> actions = new List<string>();
            bool isDeepSession = session.TranscriptSegments.Count > 3;

            if (isDeepSession)
            {
                themes.Add("Deep Reflection");
                themes.Add("Emotional Processing");
                themes.Add("Future Planning");
                
                actions.Add("Journal for 5 minutes about your realization.");
                actions.Add("Schedule a follow-up focused session.");
            }
            else
            {
                themes.Add("Daily Routine");
                themes.Add("Status Check");
                themes.Add("Mindfulness");
                
                actions.Add("Take a 2-minute box breathing pause.");
            }

            session.Summary = new SessionSummary
            {
                SessionId = sessionId,
                Segments = new List<TranscriptSegment>(session.TranscriptSegments), 
                GeneratedAt = DateTime.UtcNow,
                Themes = themes,
                MicroActions = actions
            };
        }

        public async Task PersistSessionAsync(string sessionId)
        {
            if (_sessions.TryGetValue(sessionId, out SessionState? session))
            {
                if (session.Summary != null)
                {
                    FilterDefinition<SessionSummary> filter = Builders<SessionSummary>.Filter.Eq(s => s.SessionId, sessionId);
                    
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
            if (_sessions.TryGetValue(sessionId, out SessionState? session) && session.Summary != null)
            {
                return session.Summary;
            }

            FilterDefinition<SessionSummary> filter = Builders<SessionSummary>.Filter.Eq(s => s.SessionId, sessionId);
            return await _summaryCollection.Find(filter).FirstOrDefaultAsync();
        }

        public void AddTranscriptSegment(string sessionId, string role, string text)
        {
            if (_sessions.TryGetValue(sessionId, out SessionState? session))
            {
                session.TranscriptSegments.Add(new TranscriptSegment 
                { 
                    Role = role, 
                    Text = text, 
                    Timestamp = DateTime.UtcNow 
                });
            }
        }
    }
}