using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.Services;
using WebApplication1.Validators;

namespace WebApplication1.EndPoints
{
    public class UserEndPoint : IEndPoint
    {
        public void MapEndPoint(IEndpointRouteBuilder routeBuilder)
        {
            var authApi = routeBuilder.MapGroup("/rpc/auth");

            authApi.MapPost("/login", async (UserLoginRequest request, IUserService userService) =>
                (await userService.Login(request)).ToHttpResult())
                .WithValidation<UserLoginRequest>()
                .RequireRateLimiting("auth");

            authApi.MapPost("/register", async (RegisterRequest request, IUserService userService) =>
                (await userService.Register(request)).ToHttpResult())
                .WithValidation<RegisterRequest>()
                .RequireRateLimiting("auth");

            authApi.MapPost("/refresh", async (RefreshRequest request, IUserService userService) =>
                (await userService.RefreshTokenAsync(request)).ToHttpResult());

            authApi.MapPost("/logout", async (LogoutRequest request, IUserService userService) =>
                (await userService.LogoutAsync(request)).ToHttpResult());

            authApi.MapGet("/user/{Guid:guid}",
                async (Guid Guid, AppDbContext db) =>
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
