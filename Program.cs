using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json.Serialization;
using WebApplication1.Data;
using WebApplication1.Models;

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
            builder.Services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.RequireHttpsMetadata = false;
                    options.SaveToken = true;

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        // 是否验证签名
                        ValidateIssuerSigningKey = true,

                        // 签名密钥
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Convert.FromBase64String(jwtSettings["SecretKey"]!)
                        ),

                        // 是否验证 Issuer
                        ValidateIssuer = true,
                        ValidIssuer = jwtSettings["Issuer"],

                        // 是否验证 Audience
                        ValidateAudience = true,
                        ValidAudience = jwtSettings["Audience"],
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.Zero
                    };

                });
            builder.Services.AddAuthorization();

            builder.Logging.ClearProviders();
            builder.Logging.AddConsole();
            builder.Logging.AddDebug();


            var app = builder.Build();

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


            // ============ 新增：自动创建数据库 ============
            using (var scope = app.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                dbContext.Database.Migrate(); // 如果数据库不存在则创建
            }
            // ============================================


            //app.MapGet("/", () => Results.Redirect("/swagger"));

            var rpcApi = app.MapGroup("/rpc/todos")
                .RequireAuthorization();

            rpcApi.MapPost("/getAll", async (AppDbContext db, HttpContext httpContext, ILogger<Program> logger) =>
            {
                var userId = httpContext.GetUserId();
                // 使用解析出的 userId
                var todos = await db.Todos
                    .Where(t => t.UserId == userId)
                    .ToListAsync();

                return Results.Ok(todos);
            });

            // 2. 获取单个 Todo（检查是否属于当前用户）
            rpcApi.MapGet("/getById/{id}", async (int id, AppDbContext db, HttpContext httpContext) =>
            {
                var userId = httpContext.GetUserId();
                var todo = await db.Todos
                    .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

                return todo is not null ? Results.Ok(todo) : Results.NotFound();
            });

            // 3. 创建 Todo（自动关联当前用户）
            rpcApi.MapPost("/create", async (CreateTodoRequest request, AppDbContext db,
                HttpContext httpContext, ILogger<Program> logger) =>
            {
                var userId = httpContext.GetUserId();
                var userGuid = httpContext.GetUserGuid();

                logger.LogInformation($"User {userGuid} creating new todo: {request.Title}");

                var newTodo = new Todo(
                    0, 
                    request.Title,
                    userId,
                    request.DueBy,
                    request.IsComplete
                );
                db.Todos.Add(newTodo);
                await db.SaveChangesAsync();

                return Results.Ok(newTodo);
            });

            // 4. 更新 Todo（检查是否属于当前用户）
            rpcApi.MapPost("/update", async (UpdateTodoRequest request, AppDbContext db,
                HttpContext httpContext) =>
            {
                var userId = httpContext.GetUserId();
                var todo = await db.Todos
                    .FirstOrDefaultAsync(t => t.Id == request.Id && t.UserId == userId);

                if (todo is null)
                {
                    return Results.NotFound(new { message = "Todo not found or you don't have permission" });
                }

                todo.Title = request.Title;
                todo.DueBy = request.DueBy;
                todo.IsComplete = request.IsComplete;

                await db.SaveChangesAsync();

                return Results.Ok(todo);
            });

            // 5. 删除 Todo（检查是否属于当前用户）
            rpcApi.MapPost("/delete", async (DeleteTodoRequest request, AppDbContext db,
                HttpContext httpContext) =>
            {
                var userId = httpContext.GetUserId();
                var todo = await db.Todos
                    .FirstOrDefaultAsync(t => t.Id == request.Id && t.UserId == userId);

                if (todo is null)
                {
                    return Results.NotFound(new { message = "Todo not found or you don't have permission" });
                }

                db.Todos.Remove(todo);
                await db.SaveChangesAsync();

                return Results.Ok(new { success = true });
            });


            var authApi = app.MapGroup("/rpc/auth");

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


            app.Run();
        }

        private static JwtSecurityToken CreatJwt(IConfigurationSection jwtSettings,List<Claim> claims)
        {
            var key = new SymmetricSecurityKey(
                Convert.FromBase64String(jwtSettings["SecretKey"]!));
            return new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(double.Parse(jwtSettings["ExpireMinutes"]!)),
                signingCredentials: new SigningCredentials(
                    key,
                    SecurityAlgorithms.HmacSha256)
            );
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