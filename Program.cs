using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using WebApplication1.Data;
using WebApplication1.EndPoints;
using WebApplication1.Events;
using WebApplication1.Extensions;
using WebApplication1.Models;
using WebApplication1.Services;
using WebApplication1.Validators;

namespace WebApplication1
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            builder.AddAppOptions();

            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(connectionString));

            builder.Services.AddRedisService(builder.Configuration);
            builder.Services.AddRabbitMqService(builder.Configuration);

            builder.Services.AddHostedService<HostedServicesInitializer>();




            builder.Services.ConfigureHttpJsonOptions(options =>
            {
                options.SerializerOptions.TypeInfoResolverChain.Insert(0, TodoJsonSerializerContext.Default);
                options.SerializerOptions.TypeInfoResolverChain.Insert(0, UserJsonSerializerContext.Default);
            });
            builder.Services.AddSwaggerExtension();

            builder.Logging.ClearProviders();
            builder.Logging.AddConsole();
            builder.Logging.AddDebug();

            builder.AddJwtService();

            // 登录/注册限流：按客户端 IP（优先取 nginx 转发的 X-Forwarded-For）固定窗口 5 次/分钟
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.AddPolicy("auth", context =>
                {
                    var forwarded = context.Request.Headers["X-Forwarded-For"].ToString();
                    var clientIp = !string.IsNullOrEmpty(forwarded)
                        ? forwarded.Split(',')[0].Trim()
                        : context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                    return RateLimitPartition.GetFixedWindowLimiter(
                        clientIp,
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 5,
                            Window = TimeSpan.FromMinutes(1),
                            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                            QueueLimit = 0
                        });
                });
            });

            builder.Services.AddHostedService<UserEventConsumer>();

            builder.Services.AddTransient<IUserService, UserService>();
            builder.Services.AddScoped<ITodoService, TodoService>();
            builder.Services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
            builder.AddEndPointsFromAssembly(Assembly.GetCallingAssembly());

            WebApplication app = builder.Build();
            app.MapEndPointExtensions();

            if (app.Environment.IsDevelopment())
            {

            }
            app.UseSwagger();
            app.UseSwaggerUI();

            app.UseRateLimiter();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseExceptionHandler(errorApp =>
            {
                errorApp.Run(async context =>
                {
                    context.Response.StatusCode = 500;
                    context.Response.ContentType = "application/json";

                    var feature = context.Features
                        .Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>();
                    if (feature?.Error != null)
                    {
                        var ex = feature.Error;
                        var logger = context.RequestServices
                            .GetRequiredService<ILogger<Program>>();
                        logger.LogError(ex, "请求处理未捕获异常: {Path}", context.Request.Path);

                        // 按环境脱敏：开发环境返回异常明细便于排查；生产环境只暴露中性文案，避免泄露内部实现
                        var isDev = app.Environment.IsDevelopment();
                        object errorResponse = isDev
                            ? new
                            {
                                Message = "An unexpected error occurred.",
                                Detail = ex.Message,
                                InnerDetail = ex.InnerException?.Message
                            }
                            : new
                            {
                                Message = "An unexpected error occurred."
                            };
                        await context.Response.WriteAsJsonAsync(errorResponse);
                    }
                });
            });

            if (app.Environment.IsDevelopment())
            {
                using (var scope = app.Services.CreateScope())
                {
                    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    dbContext.Database.Migrate();  // 开发时自动应用
                }
            }

            app.Run();
        }
    }
}
