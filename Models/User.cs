using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace WebApplication1.Models
{
    public class User
    {
        public int Id { get; set; }
        public Guid Guid { get; set; }

        [Required]
        [MaxLength(50)]
        public string? UserName { get; set; }

        [Required]
        [EmailAddress]
        public string? Email { get; set; }

        [Required]
        public string? PasswordHash { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime LastLoginAt { get; set; }

        public bool IsActive { get; set; } = true;

        public ICollection<Todo>? Todos { get; set; }
    }

    public class UserInfoDto
    {
        public Guid Guid { get; set; }

        public string UserName { get; set; } = "";

        public string? Email { get; set; }
    }
    public record UserLoginRequest(string UserName, string Password);
    public record UserLoginResponse(string? Token, Guid? Guid,string? UserName);

    public record RegisterRequest(string UserName, string Password, string? Email);
    public record RegisterResponse(string UserName, string? Email);

    [JsonSerializable(typeof(UserLoginRequest))]
    [JsonSerializable(typeof(UserLoginResponse))]
    [JsonSerializable(typeof(RegisterRequest))]
    [JsonSerializable(typeof(RegisterResponse))]
    internal partial class UserJsonSerializerContext : JsonSerializerContext
    {
    }
}
