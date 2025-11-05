using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;

namespace backend.NewFolder
{
    public class ChatHub : Hub
    {
        // 🔹 Store user connections (userId -> connectionId mapping)
        private static ConcurrentDictionary<string, string> _userConnections = new();

        public override async Task OnConnectedAsync()
        {
            var userId = Context.GetHttpContext()?.Request.Query["userId"].ToString();

            if (!string.IsNullOrEmpty(userId))
            {
                _userConnections[userId] = Context.ConnectionId;
                Console.WriteLine($"✅ User {userId} connected with ConnectionId: {Context.ConnectionId}");
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userId = _userConnections.FirstOrDefault(x => x.Value == Context.ConnectionId).Key;

            if (userId != null)
            {
                _userConnections.TryRemove(userId, out _);
                Console.WriteLine($"❌ User {userId} disconnected");
            }

            await base.OnDisconnectedAsync(exception);
        }

        // 🔹 Send message to specific user
        public static async Task SendMessageToUser(IHubContext<ChatHub> hubContext, string receiverId, object message)
        {
            if (_userConnections.TryGetValue(receiverId, out var connectionId))
            {
                await hubContext.Clients.Client(connectionId).SendAsync("ReceiveMessage", message);
                Console.WriteLine($"📤 Message sent to user {receiverId}");
            }
            else
            {
                Console.WriteLine($"⚠️ User {receiverId} is not connected");
            }
        }
    }
}