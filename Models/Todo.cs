using System.Text.Json.Serialization;

namespace WebApplication1.Models
{
    // 数据模型（保持不变）
    public class Todo
    {
        public int Id { get; set; }
        public string? Title { get; set; }
        public DateOnly? DueBy { get; set; }
        public bool IsComplete { get; set; }

        public int UserId { get; set; }
        public User? User { get; set; }
    }


    // RPC 请求模型（保持不变）
    public record CreateTodoRequest(string Title, DateOnly? DueBy = null, bool IsComplete = false);
    public record UpdateTodoRequest(int Id, string Title, DateOnly? DueBy = null, bool IsComplete = false);
    public record DeleteTodoRequest(int Id);

    [JsonSerializable(typeof(Todo[]))]
    [JsonSerializable(typeof(CreateTodoRequest))]
    [JsonSerializable(typeof(UpdateTodoRequest))]
    [JsonSerializable(typeof(DeleteTodoRequest))]
    internal partial class TodoJsonSerializerContext : JsonSerializerContext
    {
    }
}
