using WebApplication1.Models;

namespace WebApplication1.Services
{
    public interface ITodoService
    {
        Task<Result<List<Todo>>> GetAllAsync(int userId);

        Task<Result<Todo>> GetByIdAsync(int id, int userId);

        Task<Result<Todo>> CreateAsync(CreateTodoRequest request, int userId, Guid userGuid);

        Task<Result<Todo>> UpdateAsync(UpdateTodoRequest request, int userId);

        Task<Result> DeleteAsync(int id, int userId);
    }
}
