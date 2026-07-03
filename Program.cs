using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json.Serialization;
using WebApplication1.Data;
using WebApplication1.EndPoints;
using WebApplication1.Models;
using WebApplication1.Services;

namespace WebApplication1
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // ============ 新增：配置 PostgreSQL 数据库 ============
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
            var jwtSettings = builder.Configuration.GetSection("JwtSettings");

            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(connectionString));
            // ==================================================

            builder.Services.ConfigureHttpJsonOptions(options =>
            {
                options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonSerializerContext.Default);
            });
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(option =>
            {
                option.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "Todo API",
                    Version = "v1",
                    Description = "A simple Todo API with JWT authentication"
                });
                option.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "JWT Authorization header using the Bearer scheme. \r\n\r\n Enter 'Bearer' [space] and then your token in the text input below.\r\n\r\nExample: \"Bearer 12345abcdef\""
                });

                option.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type =ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        new string[] {}
                    }
                });
            });


            builder.Logging.ClearProviders();
            builder.Logging.AddConsole();
            builder.Logging.AddDebug();

            builder.AddEndPointExtensions();
            builder.AddJwtService(jwtSettings);

            WebApplication app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseExceptionHandler(errorApp =>
            {
                errorApp.Run(async context =>
                {
                    context.Response.StatusCode = 500;
                    context.Response.ContentType = "application/json";

                    var exceptionHandlerPathFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>();
                    if (exceptionHandlerPathFeature?.Error != null)
                    {
                        var errorResponse = new
                        {
                            Message = "An unexpected error occurred.",
                            Detail = exceptionHandlerPathFeature.Error.Message
                        };
                        await context.Response.WriteAsJsonAsync(errorResponse);
                    }
                });
            });

            using (var scope = app.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                dbContext.Database.Migrate(); // 如果数据库不存在则创建
            }

            app.Run();
        }


    }

    // 数据模型（保持不变）
    public class Todo
    {
        public int Id { get; set; }
        public string? Title { get; set; }
        public DateOnly? DueBy { get; set; }
        public bool IsComplete { get; set; }

        public int UserId { get; set; }
        public User? User { get; set; }
        public Todo(int Id, string Title, int UserId, DateOnly? DueBy = null, bool IsComplete = false)
        {
            this.Id = Id;
            this.Title = Title;
            this.DueBy = DueBy;
            this.IsComplete = IsComplete;
            this.UserId = UserId;
        }
    }

    // RPC 请求模型（保持不变）
    public record CreateTodoRequest(string Title, DateOnly? DueBy = null, bool IsComplete = false);
    public record UpdateTodoRequest(int Id, string Title, DateOnly? DueBy = null, bool IsComplete = false);
    public record DeleteTodoRequest(int Id);
    public record UserLoginRequest(string UserName,string Password);
    public record RegisterRequest(string UserName,string Password,string? Email);

    [JsonSerializable(typeof(Todo[]))]
    [JsonSerializable(typeof(CreateTodoRequest))]
    [JsonSerializable(typeof(UpdateTodoRequest))]
    [JsonSerializable(typeof(DeleteTodoRequest))]
    internal partial class AppJsonSerializerContext : JsonSerializerContext
    {
    }
}