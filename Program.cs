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

            builder.Services.AddSingleton<RedisService>();
            builder.Services.AddHostedService<RedisHostedService>();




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

            builder.Services.AddSingleton<RabbitMqService>();
            builder.Services.AddHostedService<RabbitMqHostedService>();

            builder.Services.AddSingleton<UserEventPublisher>();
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

                        var errorResponse = new
                        {
                            Message = "An unexpected error occurred.",
                            Detail = ex.Message,
                            InnerDetail = ex.InnerException?.Message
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
