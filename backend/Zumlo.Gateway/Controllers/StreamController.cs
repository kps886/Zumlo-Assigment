using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Zumlo.Gateway.Enums;
using Zumlo.Gateway.Models;
using Zumlo.Gateway.Services;

namespace Zumlo.Gateway.Controllers
{
    [ApiController]
    public class StreamController : ControllerBase
    {
        private readonly string[] _mockTranscriptWords = { "Hello", "I", "am", "testing", "the", "live", "transcription", "feature", "with", "Zumlo", "assistant." };
        private readonly ILogger<StreamController> _logger;
        private readonly SessionService _sessionService;
        private readonly StreamHelper _streamHelper = new StreamHelper();

        public StreamController(ILogger<StreamController> logger, SessionService sessionService)
        {
            _logger = logger;
            _sessionService = sessionService;
        }

        [HttpGet("/ws")]
        public async Task Get()
        {
            if (HttpContext.WebSockets.IsWebSocketRequest)
            {
                using WebSocket webSocket = await HttpContext.WebSockets.AcceptWebSocketAsync();
                _logger.LogInformation("WebSocket connection established");

                await HandleSession(webSocket);
            }
            else
            {
                HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            }
        }

        private async Task HandleSession(WebSocket webSocket)
        {
            Byte[] buffer = new byte[1024 * 4];
            string sessionId = Guid.NewGuid().ToString();
            _sessionService.CreateSession(sessionId);
            _logger.LogInformation($"New session started: {sessionId}");
            while (webSocket.State == WebSocketState.Open)
            {
                using MemoryStream ms = new MemoryStream();
                WebSocketReceiveResult result;
                do
                {
                    result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                    ms.Write(buffer, 0, result.Count);
                }
                while (!result.EndOfMessage);

                if (result.MessageType == WebSocketMessageType.Text)
                {
                    ms.Seek(0, SeekOrigin.Begin);
                    using StreamReader reader = new StreamReader(ms, Encoding.UTF8);
                    string jsonString = await reader.ReadToEndAsync();
                    try
                    {
                        WebSocketMessage? message = JsonSerializer.Deserialize<WebSocketMessage>(jsonString);
                        if (message == null) continue;
                        SessionState? session = _sessionService.GetSession(sessionId);
                        switch (message.Type)
                        {
                            case MessageTypes.SessionStart:
                                if (session != null && session.Status != SessionStatus.Created) 
                                {
                                    await _streamHelper.SendError(webSocket, "PROTOCOL_VIOLATION", "Session already active.");
                                    continue;
                                }
                                _sessionService.UpdateStatus(sessionId, SessionStatus.Recording);
                                _logger.LogInformation($"[{sessionId}] Session Start received");
                                break;

                            case MessageTypes.AudioChunk:
                                try
                                {
                                    if (session == null || session.Status != SessionStatus.Recording)
                                    {
                                        await _streamHelper.SendError(webSocket, "PROTOCOL_VIOLATION", "Session not in Recording state. Send session.start first.");
                                        continue;
                                    }
                                    if (message.Payload is JsonElement element)
                                    {
                                        AudioChunkPayload chunkPayload = element.Deserialize<AudioChunkPayload>()!;
                                        if (!string.IsNullOrEmpty(chunkPayload.Data) && chunkPayload != null)
                                        {
                                            _logger.LogInformation($"[{sessionId}] Received Chunk Index: {chunkPayload.ChunkIndex}, Size: {chunkPayload.Data.Length} chars");
                                            _sessionService.UpdateStatus(sessionId, SessionStatus.Recording);
                                            byte[] audioBytes = Convert.FromBase64String(chunkPayload.Data);
                                            AudioAppendResult appendResult = _sessionService.AppendAudio(sessionId, audioBytes, chunkPayload.ChunkIndex);

                                            switch (appendResult)
                                            {
                                                case AudioAppendResult.Success:
                                                    _logger.LogInformation($"[{sessionId}] Processed Chunk #{chunkPayload.ChunkIndex} ({audioBytes.Length} bytes)");
                                                    if (chunkPayload.ChunkIndex % 5 == 0)
                                                    {
                                                        int wordIndex = (chunkPayload.ChunkIndex / 5) % _mockTranscriptWords.Length;
                                                        string partialText = _mockTranscriptWords[wordIndex] + " ";

                                                        WebSocketMessage transcriptMsg = new WebSocketMessage
                                                        {
                                                            Type = MessageTypes.TranscriptPartial,
                                                            Payload = new { text = partialText }
                                                        };
                                                        
                                                        string transcriptJson = JsonSerializer.Serialize(transcriptMsg);
                                                        byte[] transcriptBytes = Encoding.UTF8.GetBytes(transcriptJson);
                                                        await webSocket.SendAsync(new ArraySegment<byte>(transcriptBytes), WebSocketMessageType.Text, true, CancellationToken.None);
                                                    }
                                                    break;
                                                
                                                case AudioAppendResult.SequenceError:
                                                    await _streamHelper.SendError(webSocket, "SEQUENCE_ERROR", $"Expected chunk index {_sessionService.GetSession(sessionId)?.NextExpectedChunkIndex}, but got {chunkPayload.ChunkIndex}");
                                                    break;
                                                
                                                case AudioAppendResult.ChunkTooLarge:
                                                    await _streamHelper.SendError(webSocket, "PAYLOAD_TOO_LARGE", "Audio chunk exceeds maximum allowed size.");
                                                    break;

                                                case AudioAppendResult.BufferFull:
                                                    _logger.LogWarning($"[{sessionId}] Buffer full. Dropping frame.");
                                                    await _streamHelper.SendError(webSocket, "BUFFER_FULL", "Session audio limit reached.");
                                                    break;

                                                case AudioAppendResult.SessionNotFound:
                                                    await _streamHelper.SendError(webSocket, "SESSION_CLOSED", "Session not found.");
                                                    break;
                                            }
                                        }
                                        else
                                        {
                                            _logger.LogWarning($"[{sessionId}] Received empty audio payload.");
                                        }
                                    }
                                }
                                catch (Exception ex)
                                {
                                    _logger.LogError($"[{sessionId}] Audio Processing Error: {ex.Message}");
                                }
                                break;

                            case MessageTypes.AudioEnd:
                                _logger.LogInformation($"[{sessionId}] Audio Stream Ended. Processing...");
                                _sessionService.UpdateStatus(sessionId, SessionStatus.Processing);
                                int totalBytes = session?.AudioBuffer.Count ?? 0;
                                _logger.LogInformation($"[{sessionId}] Total audio received: {totalBytes} bytes");
                                await SimulateAssistantResponse(webSocket, sessionId);
                                break;

                            case MessageTypes.SessionEnd:
                                _sessionService.UpdateStatus(sessionId, SessionStatus.Completed);
                                _sessionService.GenerateSummary(sessionId);
                                await _sessionService.PersistSessionAsync(sessionId);
                                
                                WebSocketMessage sessionEndMsg = new WebSocketMessage
                                {
                                    Type = MessageTypes.SessionEnd,
                                    Payload = new { sessionId = sessionId }
                                };
                                string sessionEndJson = JsonSerializer.Serialize(sessionEndMsg);
                                byte[] sessionEndBytes = Encoding.UTF8.GetBytes(sessionEndJson);
                                await webSocket.SendAsync(new ArraySegment<byte>(sessionEndBytes), WebSocketMessageType.Text, true, CancellationToken.None);
                                break;

                            default:
                                _logger.LogWarning($"Unknown message type: {message.Type}");
                                break;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError($"Error parsing message: {ex.Message}");
                    }
                }
                else if (result.MessageType == WebSocketMessageType.Close)
                {
                    _logger.LogInformation("WebSocket connection closed by client");
                    await webSocket.CloseAsync(result.CloseStatus!.Value, result.CloseStatusDescription, CancellationToken.None);
                }
            }
        }

        private async Task SimulateAssistantResponse(WebSocket webSocket, string sessionId)
        {
            _sessionService.AddTranscriptSegment(sessionId, "User", "(Audio Content Processed)");
            string fullResponse = "I received your audio and have processed it successfully.";
            _sessionService.AddTranscriptSegment(sessionId, "Assistant", fullResponse);
            _sessionService.UpdateStatus(sessionId, SessionStatus.Responding);
            string[] words = fullResponse.Split(' ');

            foreach (string word in words)
            {
                AssistantDeltaPayload responsePayload = new AssistantDeltaPayload { Text = word + " " };
                WebSocketMessage responseMsg = new WebSocketMessage
                {
                    Type = MessageTypes.AssistantDelta,
                    Payload = responsePayload
                };

                string json = JsonSerializer.Serialize(responseMsg);
                byte[] bytes = Encoding.UTF8.GetBytes(json);

                await webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
                await Task.Delay(350);
            }
            WebSocketMessage completeMsg = new WebSocketMessage
            {
                Type = MessageTypes.AssistantComplete,
                Payload = new { sessionId = sessionId }
            };

            string completeJson = JsonSerializer.Serialize(completeMsg);
            byte[] completeBytes = Encoding.UTF8.GetBytes(completeJson);
            await webSocket.SendAsync(new ArraySegment<byte>(completeBytes), WebSocketMessageType.Text, true, CancellationToken.None);
        }
    }
}