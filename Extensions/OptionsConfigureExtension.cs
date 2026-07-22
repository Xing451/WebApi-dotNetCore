using WebApplication1.Services;

namespace WebApplication1.Extensions
{
    public static class OptionsConfigureExtension
    {
        public static void AddAppOptions(
            this WebApplicationBuilder builder)
        {
            var configuration = builder.Configuration;
            builder.Services.Configure<JwtOptions>(configuration.GetSection("JwtSettings"));
            builder.Services.Configure<RabbitMqOptions>(configuration.GetSection("RabbitMq"));
            builder.Services.Configure<RedisOptions>(configuration.GetSection("Redis"));
        }
    }
}
