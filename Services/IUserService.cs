using WebApplication1.Models;

namespace WebApplication1.Services
{
    public interface IUserService
    {
        Task<Result<UserLoginResponse>> Login(UserLoginRequest request);

        Task<Result<RegisterResponse>> Register(RegisterRequest request);

        Task<Result<UserInfoDto>> GetInfoAsync(Guid userGuid);

        Task<Result<RefreshResponse>> RefreshTokenAsync(RefreshRequest request);

        Task<Result> LogoutAsync(LogoutRequest request);
    }
}
