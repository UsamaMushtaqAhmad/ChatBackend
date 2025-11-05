using backend.Dto;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace backend.Service.NewFolder1
{
    public interface IFriendService
    {
        Task<List<AuthResponseDto>> GetUsersByShortIdAsync(string shortId);
        Task<bool> SendFriendRequestAsync(FriendRequestDto dto);
        Task<List<FriendRequestStatusDto>> GetPendingRequestsAsync(Guid receiverId);
        Task<bool> RespondToRequestAsync(FriendRequestStatusDto dto);
        Task<List<FriendRequestDto>> GetFriendsAsync(Guid userId);
    }
}
