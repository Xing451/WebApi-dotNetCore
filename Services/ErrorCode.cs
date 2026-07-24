namespace WebApplication1.Services
{
    public enum ErrorCode
    {
        None,

        UserNameExists,

        EmailExists,

        InvalidPassword,

        InvalidEmail,

        TodoNotFound,

        UserNotFound,

        AuthenticationFailed,

        RefreshTokenInvalid
    }
}
