namespace backend.Dto
{
    public class AuthResponseDto
    {
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
        public Guid UserId { get; set; }
        public string ShortId { get; set; }
        public string Username { get; set; }
    }
}
