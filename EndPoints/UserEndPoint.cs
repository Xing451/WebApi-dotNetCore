using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.EndPoints
{
    public class UserEndPoint : IEndPoint
    {
        public void MapEndPoint(IEndpointRouteBuilder routeBuilder)
        {
            var authApi = routeBuilder.MapGroup("/rpc/auth");

            authApi.MapPost("/login",
                async (
                    UserLoginRequest request,
                    AppDbContext db, ILogger<Program> logger) =>
                {
                    var user = await db.User
                        .FirstOrDefaultAsync(x => x.UserName == request.UserName);

                    if (user == null)
                    {
                        logger.LogInformation("user not found");
                        return Results.Unauthorized();
                    }

                    if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
                    {
                        logger.LogInformation("password is error");
                        return Results.Unauthorized();
                    }

                    var key = new SymmetricSecurityKey(
                        Convert.FromBase64String(jwtSettings["SecretKey"]!));

                    var claims = new List<Claim>
                    {
                        // 使用 Guid 作为用户标识
                        new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                        new Claim(JwtRegisteredClaimNames.UniqueName, user.Guid.ToString()),
                        new Claim(ClaimTypes.Name, user.UserName!)
                    };

                    var token = CreatJwt(jwtSettings, claims);
                    var jwt = new JwtSecurityTokenHandler().WriteToken(token);

                    // 更新最后登录时间
                    user.LastLoginAt = DateTime.UtcNow;
                    await db.SaveChangesAsync();

                    return Results.Ok(new
                    {
                        accessToken = jwt,
                        userId = user.Guid,  // 返回 Guid
                        userName = user.UserName
                    });
                });

            authApi.MapPost("/register",
                async (
                    RegisterRequest request,
                    AppDbContext db) =>
                {
                    // 1. 验证用户名是否已存在
                    var existingUser = await db.User
                        .FirstOrDefaultAsync(x => x.UserName == request.UserName);

                    if (existingUser != null)
                        return Results.Conflict(new { message = "用户名已存在" });

                    // 2. 验证邮箱是否已存在
                    var existingEmail = await db.User
                        .FirstOrDefaultAsync(x => x.Email == request.Email);

                    if (existingEmail != null)
                        return Results.Conflict(new { message = "邮箱已被注册" });

                    // 3. 验证密码强度
                    if (string.IsNullOrEmpty(request.Password) || request.Password.Length < 6)
                        return Results.BadRequest(new { message = "密码长度至少6位" });

                    // 4. 验证邮箱格式
                    if (string.IsNullOrEmpty(request.Email) || !request.Email.Contains("@"))
                        return Results.BadRequest(new { message = "请输入有效的邮箱地址" });

                    // 5. 创建密码哈希
                    var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

                    // 6. 创建新用户（Id 由数据库自动生成，Guid 手动创建）
                    var newUser = new User
                    {
                        Guid = Guid.NewGuid(),  // 生成公开ID
                        UserName = request.UserName,
                        Email = request.Email,
                        PasswordHash = passwordHash,
                        CreatedAt = DateTime.UtcNow,
                        LastLoginAt = DateTime.UtcNow,
                        IsActive = true
                    };

                    // 7. 保存到数据库
                    await db.User.AddAsync(newUser);
                    await db.SaveChangesAsync();

                    // 8. 返回成功信息（返回 Guid）
                    return Results.Ok(new
                    {
                        userId = newUser.Guid,  // 返回 Guid
                        userName = newUser.UserName,
                        email = newUser.Email,
                        message = "注册成功"
                    });
                });

            // 如果需要通过 Guid 获取用户信息的接口
            authApi.MapGet("/user/{Guid:guid}",
                async (
                    Guid Guid,
                    AppDbContext db) =>
                {
                    var user = await db.User
                        .FirstOrDefaultAsync(x => x.Guid == Guid);

                    if (user == null)
                        return Results.NotFound(new { message = "用户不存在" });

                    return Results.Ok(new
                    {
                        userId = user.Guid,
                        userName = user.UserName,
                        email = user.Email,
                        createdAt = user.CreatedAt,
                        isActive = user.IsActive
                    });
                });
        }
    }
}
