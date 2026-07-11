using FluentValidation;

namespace WebApplication1.Validators
{
    public static class ValidationFilterExtensions
    {
        public static RouteHandlerBuilder WithValidation<T>(this RouteHandlerBuilder builder)
        {
            return builder.AddEndpointFilter(async (context, next) =>
            {
                // 从请求参数中找到 T 类型的实例
                var arg = context.Arguments.OfType<T>().FirstOrDefault();
                if (arg is null)
                    return Results.Problem(detail: $"未找到 {typeof(T).Name} 请求参数",
                        statusCode: StatusCodes.Status400BadRequest);

                // 从 DI 获取验证器
                var validator = context.HttpContext.RequestServices
                    .GetService<IValidator<T>>();

                if (validator is null)
                    return await next(context);

                var result = await validator.ValidateAsync(arg);

                if (!result.IsValid)
                {
                    var errors = result.Errors
                        .GroupBy(e => e.PropertyName)
                        .ToDictionary(
                            g => g.Key,
                            g => g.Select(e => e.ErrorMessage).ToArray()
                        );

                    return Results.ValidationProblem(errors);
                }

                return await next(context);
            });
        }
    }
}
