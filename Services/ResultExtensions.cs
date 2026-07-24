namespace WebApplication1.Services
{
    public static class ResultExtensions
    {
        public static IResult ToHttpResult<T>(this Result<T> result)
        {
            return result.IsSuccess
                ? Results.Ok(result.Data)
                : result.ErrorCode switch
                {
                    ErrorCode.TodoNotFound
                        => Results.NotFound(new { message = result.ErrorMessage }),

                    ErrorCode.UserNameExists or ErrorCode.EmailExists
                        => Results.Conflict(new { message = result.ErrorMessage }),

                    ErrorCode.InvalidPassword or ErrorCode.InvalidEmail
                        => Results.BadRequest(new { message = result.ErrorMessage }),

                    ErrorCode.AuthenticationFailed
                        => Results.Unauthorized(),

                    ErrorCode.RefreshTokenInvalid
                        => Results.Unauthorized(),

                    _ => Results.BadRequest(new { message = result.ErrorMessage })
                };
        }

        public static IResult ToHttpResult(this Result result)
        {
            return result.IsSuccess
                ? Results.Ok(new { success = true })
                : result.ErrorCode switch
                {
                    ErrorCode.TodoNotFound
                        => Results.NotFound(new { message = result.ErrorMessage }),

                    _ => Results.BadRequest(new { message = result.ErrorMessage })
                };
        }
    }
}
