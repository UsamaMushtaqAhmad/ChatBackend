using backend.Dto;
using backend.Service.NewFolder1;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class FriendController : ControllerBase
    {
        private readonly IFriendService _friendService;

        public FriendController(IFriendService friendService)
        {
            _friendService = friendService;
        }

        // ✅ 1. Get user by shortId
        [HttpGet("shortid/{shortId}")]
        public async Task<IActionResult> GetUsersByShortId(string shortId)
        {
            var result = await _friendService.GetUsersByShortIdAsync(shortId);
            return Ok(result);
        }

        // ✅ 2. Send friend request
        [HttpPost("send")]
        public async Task<IActionResult> SendFriendRequest([FromBody] FriendRequestDto dto)
        {
            var success = await _friendService.SendFriendRequestAsync(dto);
            if (!success)
                return BadRequest(new { message = "Friend request already exists." });

            return Ok(new { message = "Friend request sent successfully." });
        }

        // ✅ 3. Get pending requests
        //[HttpGet("pending/{receiverId}")]
        //public async Task<IActionResult> GetPendingRequests(Guid receiverId)
        //{
        //    var result = await _friendService.GetPendingRequestsAsync(receiverId);
        //    return Ok(result);
        //}

        [HttpGet("pending/{receiverId}")]
        public async Task<IActionResult> GetPendingRequests(string receiverId)
        {
            try
            {
                Console.WriteLine($"🔹 Received receiverId: {receiverId}");

                if (!Guid.TryParse(receiverId, out Guid receiverGuid))
                {
                    Console.WriteLine($"❌ Invalid Guid format: {receiverId}");
                    return BadRequest("Invalid receiver ID format");
                }

                Console.WriteLine($"🔹 Searching requests for ReceiverId: {receiverGuid}");

                var result = await _friendService.GetPendingRequestsAsync(receiverGuid);

                Console.WriteLine($"🔹 Found {result.Count} pending requests");

                if (result.Count > 0)
                {
                    foreach (var request in result)
                    {
                        Console.WriteLine($"📩 Request: Sender={request.SenderId}, Receiver={request.ReceiverId}, Status={request.Status}");
                    }
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error in GetPendingRequests: {ex.Message}");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // ✅ 4. Respond to request
        [HttpPost("respond")]
        public async Task<IActionResult> RespondToRequest([FromBody] FriendRequestStatusDto dto)
        {
            var success = await _friendService.RespondToRequestAsync(dto);
            if (!success)
                return NotFound(new { message = "Request not found." });

            return Ok(new { message = $"Request {dto.Status.ToLower()} successfully." });
        }

        // ✅ 5. Get accepted friends
        [HttpGet("friends/{userId}")]
        public async Task<IActionResult> GetFriends(Guid userId)
        {
            var result = await _friendService.GetFriendsAsync(userId);
            return Ok(result);
        }
    }
}
