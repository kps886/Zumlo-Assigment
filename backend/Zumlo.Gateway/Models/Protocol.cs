using System.Text.Json.Serialization;

namespace Zumlo.Gateway.Models
{
    public class WebSocketMessage
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;
        
        [JsonPropertyName("payload")]
        public object? Payload { get; set; }
    }
    public class SessionStartPayload
    {
        [JsonPropertyName("userId")]
        public string UserId { get; set; } = string.Empty;
        
        [JsonPropertyName("config")]
        public Dictionary<string, string>? Config { get; set; }
    }

    public class AudioChunkPayload
    {
        [JsonPropertyName("chunkIndex")]
        public int ChunkIndex { get; set; }

        [JsonPropertyName("data")]
        public string Data { get; set; } = string.Empty;
    }

    public class AssistantDeltaPayload
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;
        
        [JsonPropertyName("isFinal")]
        public bool IsFinal { get; set; }
    }

    public static class MessageTypes
    {
        public const string SessionStart = "session.start";
        public const string AudioChunk = "audio.chunk";
        public const string AudioEnd = "audio.end";
        public const string SessionEnd = "session.end";
        public const string TranscriptPartial = "transcript.partial";
        public const string AssistantDelta = "assistant.delta";
        public const string AssistantComplete = "assistant.complete";
        public const string Error = "error";
    }
}