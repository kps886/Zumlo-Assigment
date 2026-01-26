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

    public class ErrorPayload
    {
        [JsonPropertyName("code")]
        public string Code { get; set; } = string.Empty;

        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;
    }
}