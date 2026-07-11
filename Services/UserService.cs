using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.IdentityModel.Tokens.Jwt;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Services
{
    public class UserService:IUserService
    {
        private readonly AppDbContext _dbContext;
        private readonly IJwtService _jwtService;
        private readonly ILogger<UserService> _logger;
        public UserService(AppDbContext dbContext, IJwtService jwtService, ILogger<UserService> logger)
        {
            _dbContext = dbContext;
            _jwtService = jwtService;
            _logger = logger;
        }
        public async Task<Result<UserLoginResponse>> Login(UserLoginRequest loginRequest)
        {

            var user = await _dbContext.User
                .FirstOrDefaultAsync(x => x.UserName == loginRequest.UserName);
            if (user == null)
            {
                _logger.LogInformation("user not found");
                return Result<UserLoginResponse>.Failure(ErrorCode.AuthenticationFailed, "user not found");
            }

            if (!BCrypt.Net.BCrypt.Verify(loginRequest.Password, user.PasswordHash))
            {
                _logger.LogInformation("password is error");
                return Result<UserLoginResponse>.Failure(ErrorCode.AuthenticationFailed, "password is error");
            }
            // 更新最后登录时间
            user.LastLoginAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync();

            var token = _jwtService.GenerateToken(user);
            var jwt = new JwtSecurityTokenHandler().WriteToken(token);

            var response = new UserLoginResponse
            (
                jwt,
                user.Guid,
                user.UserName
            );
            return Result<UserLoginResponse>.Success(response);
        }

        public async Task<Result<RegisterResponse>> Register(RegisterRequest request)
        {
            var existingUser =
                await _dbContext.User
                .FirstOrDefaultAsync(x =>
                    x.UserName == request.UserName);

            if (existingUser != null)
            {
                return Result<RegisterResponse>.Failure(
                    ErrorCode.UserNameExists,
                    "用户名已存在");
            }

            if (!string.IsNullOrEmpty(request.Email) &&
                await _dbContext.User.AnyAsync(x => x.Email == request.Email))
            {
                return Result<RegisterResponse>.Failure(
                    ErrorCode.EmailExists,
                    "邮箱已被注册");
            }

            if (request.Password.Length < 6)
            {
                return Result<RegisterResponse>.Failure(
                    ErrorCode.InvalidPassword,
                    "密码长度至少6位");
            }

            var user = new User
            {
                Guid = Guid.NewGuid(),
                UserName = request.UserName,
                Email = request.Email,
                PasswordHash =
                    BCrypt.Net.BCrypt.HashPassword(request.Password)
            };

            await _dbContext.User.AddAsync(user);
            await _dbContext.SaveChangesAsync();

            return Result<RegisterResponse>.Success(
                new RegisterResponse(
                    user.UserName,
                    user.Email
                ));
        }
        public void GetInfo(User user)
        {

        }


    }
}
