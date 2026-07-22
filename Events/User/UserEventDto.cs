namespace WebApplication1.Events
{
    public record UserRegisteredEvent(
        int UserId,
        string Email
    );
}
