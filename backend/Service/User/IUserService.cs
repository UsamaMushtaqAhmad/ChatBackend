using backend.Dto;

namespace backend.Service.User
{
    public interface IUserService
    {

        Task<AuthResponseDto> RegisterAsync(RegisterDto dto);
        Task<AuthResponseDto?> LoginAsync(LogionDto dto);
        Task<string> GenerateShortIdAsync();
    }
}
