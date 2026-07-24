using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;
using System.Text.Json;
using WebApplication1.Data;
using WebApplication1.Events;
using WebApplication1.Models;

namespace WebApplication1.Services
{
    public class UserService : IUserService
    {
        private readonly AppDbContext _dbContext;
        private readonly IJwtService _jwtService;
        private readonly ILogger<UserService> _logger;
        private readonly RedisService _redis;
        private readonly UserEventPublisher _eventPublisher;


        public UserService(
            AppDbContext dbContext,
            IJwtService jwtService,
            ILogger<UserService> logger,
            RedisService redis,
            UserEventPublisher eventPublisher)
        {
            _dbContext = dbContext;
            _jwtService = jwtService;
            _logger = logger;
            _redis = redis;
            _eventPublisher = eventPublisher;
        }


        /// <summary>
        /// 用户登录
        /// </summary>
        public async Task<Result<UserLoginResponse>> Login(UserLoginRequest loginRequest)
        {
            var user = await _dbContext.User
                .FirstOrDefaultAsync(x => x.UserName == loginRequest.UserName);


            if (user == null)
            {
                _logger.LogInformation("user not found");

                return Result<UserLoginResponse>.Failure(
                    ErrorCode.AuthenticationFailed,
                    "user not found");
            }


            if (!BCrypt.Net.BCrypt.Verify(
                    loginRequest.Password,
                    user.PasswordHash))
            {
                _logger.LogInformation("password is error");

                return Result<UserLoginResponse>.Failure(
                    ErrorCode.AuthenticationFailed,
                    "password is error");
            }


            // 更新最后登录时间
            user.LastLoginAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();



            // 生成JWT
            var token = _jwtService.GenerateToken(user);

            var jwt =
                new JwtSecurityTokenHandler()
                .WriteToken(token);



            // 登录成功后缓存用户信息
            await CacheUserInfoAsync(user);

            // 生成并存储刷新令牌（Redis，7 天），用于无感续期
            var refreshToken = _jwtService.GenerateRefreshToken();
            await _redis.GetDatabase().StringSetAsync(
                $"RefreshToken:{user.Guid}",
                refreshToken,
                TimeSpan.FromDays(7));

            var response = new UserLoginResponse
            (
                jwt,
                user.Guid,
                user.UserName,
                refreshToken
            );
            return Result<UserLoginResponse>.Success(response);
        }



        /// <summary>
        /// 用户注册
        /// </summary>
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
                await _dbContext.User.AnyAsync(
                    x => x.Email == request.Email))
            {
                return Result<RegisterResponse>.Failure(
                    ErrorCode.EmailExists,
                    "邮箱已被注册");
            }



            if (request.Password.Length < 6)
            {
                return Result<RegisterResponse>.Failure(
                    ErrorCode.InvalidPassword,
                    "密码长度不能小于6位");
            }



            var user = new User
            {
                Guid = Guid.NewGuid(),

                UserName = request.UserName,

                Email = request.Email,

                PasswordHash =
                    BCrypt.Net.BCrypt.HashPassword(
                        request.Password)
            };



            await _dbContext.User.AddAsync(user);

            await _dbContext.SaveChangesAsync();


            // 发布用户注册事件
            try
            {
                await _eventPublisher.Publish(
                    new UserRegisteredEvent(user.Id, user.Email ?? ""));
            }
            catch (Exception ex)
            {
                // 事件发布失败不应阻塞注册流程，记录日志即可
                _logger.LogWarning(ex, "发布用户注册事件失败: UserId={UserId}", user.Id);
            }


            return Result<RegisterResponse>.Success(
                new RegisterResponse(
                    user.UserName,
                    user.Email
                ));
        }


        /// <summary>
        /// 用刷新令牌换取新的访问令牌（并轮换刷新令牌）
        /// </summary>
        public async Task<Result<RefreshResponse>> RefreshTokenAsync(RefreshRequest request)
        {
            var redisDb = _redis.GetDatabase();
            var stored = await redisDb.StringGetAsync($"RefreshToken:{request.UserGuid}");

            if (stored.IsNullOrEmpty || stored != request.RefreshToken)
            {
                return Result<RefreshResponse>.Failure(
                    ErrorCode.RefreshTokenInvalid,
                    "刷新令牌无效或已失效，请重新登录");
            }

            var user = await _dbContext.User
                .FirstOrDefaultAsync(x => x.Guid == request.UserGuid);

            if (user == null)
            {
                return Result<RefreshResponse>.Failure(
                    ErrorCode.UserNotFound,
                    "用户不存在");
            }

            // 轮换：删除旧刷新令牌，签发新的，降低被盗用风险
            await redisDb.KeyDeleteAsync($"RefreshToken:{request.UserGuid}");

            var newRefreshToken = _jwtService.GenerateRefreshToken();
            await redisDb.StringSetAsync(
                $"RefreshToken:{request.UserGuid}",
                newRefreshToken,
                TimeSpan.FromDays(7));

            var token = _jwtService.GenerateToken(user);
            var jwt = new JwtSecurityTokenHandler().WriteToken(token);

            return Result<RefreshResponse>.Success(
                new RefreshResponse(jwt, newRefreshToken, user.Guid, user.UserName ?? ""));
        }


        /// <summary>
        /// 登出：使刷新令牌失效
        /// </summary>
        public async Task<Result> LogoutAsync(LogoutRequest request)
        {
            await _redis.GetDatabase()
                .KeyDeleteAsync($"RefreshToken:{request.UserGuid}");

            return Result.Success();
        }



        /// <summary>
        /// 获取用户信息
        /// Redis缓存
        /// </summary>
        public async Task<Result<UserInfoDto>> GetInfoAsync(Guid userGuid)
        {

            var redisDb = _redis.GetDatabase();


            var cacheKey =
                $"UserInfo:{userGuid}";



            var cachedUser =
                await redisDb.StringGetAsync(cacheKey);



            // Redis命中
            if (!cachedUser.IsNullOrEmpty)
            {

                var userInfo =
                    JsonSerializer.Deserialize<UserInfoDto>(
                        cachedUser!);


                if (userInfo != null)
                {
                    return Result<UserInfoDto>.Success(userInfo);
                }

            }



            // Redis没有，查询数据库
            var user =
                await _dbContext.User
                .FirstOrDefaultAsync(
                    x => x.Guid == userGuid);



            if (user == null)
            {
                return Result<UserInfoDto>.Failure(
                    ErrorCode.UserNotFound,
                    "User not found");
            }



            var dto = new UserInfoDto
            {
                Guid = user.Guid,

                UserName = user.UserName,

                Email = user.Email
            };



            // 写入Redis
            await redisDb.StringSetAsync(
                cacheKey,
                JsonSerializer.Serialize(dto),
                TimeSpan.FromHours(1));



            return Result<UserInfoDto>.Success(dto);
        }



        /// <summary>
        /// 缓存用户信息
        /// </summary>
        private async Task CacheUserInfoAsync(User user)
        {

            var redisDb = _redis.GetDatabase();


            var dto = new UserInfoDto
            {
                Guid = user.Guid,

                UserName = user.UserName,

                Email = user.Email
            };


            await redisDb.StringSetAsync(
                $"UserInfo:{user.Guid}",
                JsonSerializer.Serialize(dto),
                TimeSpan.FromHours(1));
        }
    }
}
