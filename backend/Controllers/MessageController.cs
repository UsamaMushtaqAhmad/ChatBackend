using backend.Dto;
using backend.Service.Massege;
using backend.Service.NewFolder1;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using backend.NewFolder;
namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MessageController : ControllerBase
    {
        private readonly IMessageService _messageService;
        private readonly IHubContext<ChatHub> _hubContext;

        public MessageController(IMessageService messageService , IHubContext<ChatHub> hubContext)
        {
            _messageService = messageService;
            _hubContext = hubContext;
        }

        // ✅ Get messages between two users
        [HttpGet("messages/{userId}/{friendId}")]
        public async Task<IActionResult> GetMessages(Guid userId, Guid friendId)
        {
            try
            {
                var messages = await _messageService.GetMessagesAsync(userId, friendId);
                return Ok(messages);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error retrieving messages: {ex.Message}");
            }
        }

        // ✅ Send message

        [HttpPost("send")]
        public async Task<IActionResult> SendMessage([FromBody] SendMessageDto messageDto)
        {
            try
            {
                Console.WriteLine($"📩 Sending message from {messageDto.SenderId} to {messageDto.ReceiverId}");

                var sentMessage = await _messageService.SendMessageAsync(messageDto);

                // 🔹 Send via SignalR to receiver
                await ChatHub.SendMessageToUser(
                    _hubContext,
                    messageDto.ReceiverId.ToString(),
                    sentMessage
                );

                Console.WriteLine($"✅ Message saved and broadcasted successfully");
                return Ok(sentMessage);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error in SendMessage: {ex.Message}");
                return StatusCode(500, $"Error sending message: {ex.Message}");
            }
        }


        // ✅ Mark message as read
        [HttpPost("read/{messageId}")]
        public async Task<IActionResult> MarkAsRead(Guid messageId)
        {
            try
            {
                var success = await _messageService.MarkAsReadAsync(messageId);
                if (!success)
                    return NotFound("Message not found");

                return Ok(new { message = "Message marked as read" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error marking message as read: {ex.Message}");
            }
        }
    }
}