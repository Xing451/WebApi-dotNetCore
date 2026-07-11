using WebApplication1.Models;

namespace WebApplication1.Services
{
    public interface IUserService
    {
        Task<Result<UserLoginResponse>> Login(UserLoginRequest request);

        Task<Result<RegisterResponse>> Register(RegisterRequest request);

        void GetInfo(User user);
    }
}
