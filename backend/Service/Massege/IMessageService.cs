using backend.Dto;

namespace backend.Service.Massege
{
    public interface IMessageService
    {
        Task<List<MessageDto>> GetMessagesAsync(Guid userId, Guid friendId);
        Task<MessageDto> SendMessageAsync(SendMessageDto messageDto);
        Task<bool> MarkAsReadAsync(Guid messageId);
    }
}
