using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Zumlo.Gateway.Enums;
using Zumlo.Gateway.Models;

namespace Zumlo.Gateway.Services
{
    public class StreamHelper
    {
        public async Task SendError(WebSocket ws, string code, string msg)
        {
            var errorMsg = new WebSocketMessage 
            { 
                Type = MessageTypes.Error, 
                Payload = new ErrorPayload { Code = code, Message = msg } 
            };
            var json = JsonSerializer.Serialize(errorMsg);
            var bytes = Encoding.UTF8.GetBytes(json);
            await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        }
    }
}