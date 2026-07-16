using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using System.Text.Json;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Services
{
    public class TodoService : ITodoService
    {
        private readonly AppDbContext _db;
        private readonly ILogger<TodoService> _logger;
        private readonly IConnectionMultiplexer _redis;

        public TodoService(AppDbContext db, ILogger<TodoService> logger, IConnectionMultiplexer redis)
        {
            _db = db;
            _logger = logger;
            _redis = redis;
        }

        public async Task<Result<List<Todo>>> GetAllAsync(int userId)
        {
            var cacheKey = $"UserAllTodo:{userId}";

            var redisDb = _redis.GetDatabase();


            var cachedTodos = await redisDb.StringGetAsync(cacheKey);


            if (!cachedTodos.IsNullOrEmpty)
            {
                if (!cachedTodos.IsNullOrEmpty)
                {
                    try
                    {
                        var todos =
                            JsonSerializer.Deserialize<List<Todo>>(cachedTodos!);

                        return Result<List<Todo>>.Success(todos ?? []);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Redis todo cache deserialize failed");

                        await redisDb.KeyDeleteAsync(cacheKey);
                    }
                }
            }

            var dbTodos = await _db.Todos
                .Where(t => t.UserId == userId)
                .ToListAsync();


            await redisDb.StringSetAsync(
                cacheKey,
                JsonSerializer.Serialize(dbTodos),
                TimeSpan.FromMinutes(10)
            );


            return Result<List<Todo>>.Success(dbTodos);
        }

        public async Task<Result<Todo>> GetByIdAsync(int id, int userId)
        {
            var todo = await _db.Todos
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

            if (todo is null)
                return Result<Todo>.Failure(ErrorCode.TodoNotFound, "Todo not found");

            return Result<Todo>.Success(todo);
        }

        public async Task<Result<Todo>> CreateAsync(CreateTodoRequest request, int userId, Guid userGuid)
        {
            _logger.LogInformation("User {UserGuid} creating new todo: {Title}", userGuid, request.Title);

            var todo = new Todo
            {
                Title = request.Title,
                DueBy = request.DueBy,
                IsComplete = request.IsComplete,
                UserId = userId
            };

            _db.Todos.Add(todo);

            await _db.SaveChangesAsync();

            await RemoveUserTodoCacheAsync(userId);

            return Result<Todo>.Success(todo);
        }

        public async Task<Result<Todo>> UpdateAsync(UpdateTodoRequest request, int userId)
        {
            var todo = await _db.Todos
                .FirstOrDefaultAsync(t => t.Id == request.Id && t.UserId == userId);

            if (todo is null)
                return Result<Todo>.Failure(ErrorCode.TodoNotFound, "Todo not found or access denied");

            todo.Title = request.Title;
            todo.DueBy = request.DueBy;
            todo.IsComplete = request.IsComplete;


            await _db.SaveChangesAsync();


            await RemoveUserTodoCacheAsync(userId);


            return Result<Todo>.Success(todo);
        }

        public async Task<Result> DeleteAsync(int id, int userId)
        {
            var todo = await _db.Todos
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

            if (todo is null)
                return Result.Failure(ErrorCode.TodoNotFound, "Todo not found or access denied");

            _db.Todos.Remove(todo);

            await _db.SaveChangesAsync();
            await RemoveUserTodoCacheAsync(userId);

            return Result.Success();
        }
        private async Task RemoveUserTodoCacheAsync(int userId)
        {
            var redisDb = _redis.GetDatabase();

            var cacheKey = $"UserAllTodo:{userId}";

            await redisDb.KeyDeleteAsync(cacheKey);
        }
    }
}
