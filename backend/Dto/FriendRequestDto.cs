namespace backend.Dto
{
    public class FriendRequestDto
    {
       public Guid Id { get; set; }
        public Guid SenderId { get; set; }
        public Guid ReceiverId { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string Username { get; set; } = string.Empty;
        public string ShortId { get; set; } = string.Empty;
        public string ReceiverShortId { get; set; } = string.Empty;



    }
}
