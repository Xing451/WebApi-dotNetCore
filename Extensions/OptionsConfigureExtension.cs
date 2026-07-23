using WebApplication1.Services;

namespace WebApplication1.Extensions
{
    public static class OptionsConfigureExtension
    {
        public static void AddAppOptions(
            this WebApplicationBuilder builder)
        {
            var configuration = builder.Configuration;

            builder.Services.AddOptions<JwtOptions>()
                .Bind(configuration.GetSection("JwtSettings"))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            builder.Services.AddOptions<RabbitMqOptions>()
                .Bind(configuration.GetSection("RabbitMq"))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            builder.Services.AddOptions<RedisOptions>()
                .Bind(configuration.GetSection("Redis"))
                .ValidateDataAnnotations()
                .ValidateOnStart();
        }
    }
}
