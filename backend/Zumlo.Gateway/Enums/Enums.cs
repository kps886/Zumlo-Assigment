namespace Zumlo.Gateway.Enums
{
    public enum SessionStatus
    {
        Created,
        Recording,
        Processing,
        Responding,
        Completed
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

    public enum AudioAppendResult
    {
        Success,
        SessionNotFound,
        ChunkTooLarge,
        BufferFull,
        SequenceError
    }
}