using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Services
{
    public class TodoService : ITodoService
    {
        private readonly AppDbContext _db;
        private readonly ILogger<TodoService> _logger;

        public TodoService(AppDbContext db, ILogger<TodoService> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<Result<List<Todo>>> GetAllAsync(int userId)
        {
            var todos = await _db.Todos
                .Where(t => t.UserId == userId)
                .ToListAsync();

            return Result<List<Todo>>.Success(todos);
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

            return Result.Success();
        }
    }
}
