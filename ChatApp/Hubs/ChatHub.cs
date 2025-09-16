using Microsoft.AspNetCore.SignalR;
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using YourProject.Data;
using YourProject.Models;

namespace YourProject.Hubs
{
    public class ChatHub : Hub
    {
     
        private readonly AppDbContext _context;
        private static readonly ConcurrentDictionary<string, string> UserConnections = new();

        public ChatHub(AppDbContext context)
        {
            _context = context;
        }

        public override async Task OnConnectedAsync()
        {
            try
            {
                var userId = Context.GetHttpContext().Request.Query["userId"];

                if (!string.IsNullOrEmpty(userId))
                {
                    // Thread-safe add/update connection
                    UserConnections.AddOrUpdate(userId, Context.ConnectionId, (key, oldValue) => Context.ConnectionId);

                    // Mark user online
                    var user = await _context.Users.FindAsync(userId);
                    if (user != null)
                    {
                        user.IsOnline = true;
                    }

                    // Fetch only the latest 50 unread messages
                    var unreadMessages = await _context.Messages
                        .Where(m => m.ReceiverUserId == userId && !m.IsRead)
                        .OrderBy(m => m.Timestamp)
                        .Take(50)
                        .ToListAsync();

                    foreach (var message in unreadMessages)
                    {
                        await Clients.Caller.SendAsync(
                            "ReceiveMessage",
                            message.SenderUserId,
                            message.MessageText,
                            message.Timestamp
                        );

                        message.IsRead = true; // mark as read
                    }

                    // Save all changes in a single DB call
                    await _context.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"OnConnectedAsync Error: {ex.Message}");
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception exception)
        {
            try
            {
                var userId = UserConnections.FirstOrDefault(x => x.Value == Context.ConnectionId).Key;

                if (!string.IsNullOrEmpty(userId))
                {
                    UserConnections.TryRemove(userId, out _);

                    // Mark user offline
                    var user = await _context.Users.FindAsync(userId);
                    if (user != null)
                    {
                        user.IsOnline = false;
                        await _context.SaveChangesAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"OnDisconnectedAsync Error: {ex.Message}");
            }

            await base.OnDisconnectedAsync(exception);
        }

        public async Task SendMessage(string senderUserId, string receiverUserId, string messageText)
        {
            try
            {
                var message = new Message
                {
                    SenderUserId = senderUserId,
                    ReceiverUserId = receiverUserId,
                    MessageText = messageText,
                    IsRead = false,
                    Timestamp = DateTime.UtcNow
                };

                _context.Messages.Add(message);

                // Send real-time if receiver is online
                if (UserConnections.TryGetValue(receiverUserId, out string connectionId))
                {
                    await Clients.Client(connectionId)
                        .SendAsync("ReceiveMessage", senderUserId, messageText, message.Timestamp);

                    message.IsRead = true; // mark as read
                }

                // Single save to DB 
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"SendMessage Error: {ex.Message}");
            }
        }
        public async Task<Dictionary<string, int>> unreadSMS(string id)
        {
            return await _context.Messages
                .Where(m => !m.IsRead && m.ReceiverUserId == id.Trim())
                .GroupBy(m => m.SenderUserId)
                .ToDictionaryAsync(g => g.Key, g => g.Count());
        }
        public async Task MarkAsRead(string receiverId, string senderId)
        {
            try
            {
                var messages = await _context.Messages
                    .Where(m => m.SenderUserId == senderId && m.ReceiverUserId == receiverId && !m.IsRead)
                    .ToListAsync();

                foreach (var message in messages)
                {
                    message.IsRead = true;
                }
                if (messages.Any())
                {
                    await _context.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"MarkAsRead Error: {ex.Message}");
            }
        }



    }
}
