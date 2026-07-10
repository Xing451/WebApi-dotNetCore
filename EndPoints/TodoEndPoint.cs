using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.DTOs;
using WebApplication1.Models;

namespace WebApplication1.EndPoints
{
    public class TodoEndPoint : IEndPoint
    {
        public void MapEndPoint(IEndpointRouteBuilder routeBuilder)
        {
            var rpcApi = routeBuilder.MapGroup("/todos")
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

                var newTodo = new Todo { 
                    DueBy = request.DueBy, 
                    IsComplete = request.IsComplete, 
                    Title = request.Title, 
                    UserId = userId 
                };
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
        }
    }
}
