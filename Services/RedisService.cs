using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace WebApplication1.Services
{
    public class RedisService:ICacheService,IHostedServiceInitializ
    {
        private IConnectionMultiplexer? _connection;
        private readonly ILogger<RedisService> _logger;
        private RedisOptions _options;
        public RedisService(ILogger<RedisService> logger, IOptions<RedisOptions> options)
        {
            _options =options.Value;
            _logger =logger;
        }
        private IDatabase _cacheDb
        {
            get
            {
                return _connection?.GetDatabase()
                    ?? throw new Exception("Redis未连接");
            }
        }
        public async Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            var config = ConfigurationOptions.Parse(_options.ConnectionString);
            config.AbortOnConnectFail = false;
            config.ConnectTimeout = 5000;

            _connection = await ConnectionMultiplexer.ConnectAsync(config);
        }

        public IDatabase GetDatabase()
        {
            return _connection.GetDatabase();
        }

        public async Task<T?> GetAsync<T>(string key)
        {
            var cache = await _cacheDb.StringGetAsync(key);
            T? t = default;
            if (!cache.IsNullOrEmpty)
            {
                try
                {
                    t = JsonSerializer.Deserialize<T>(cache!);
                }
                catch(Exception ex)
                {
                    _logger.LogError(ex, "Redis todo cache deserialize failed");
                }
            }
            return t;
        }

        public async Task SetAsync<T>(string key, T value, TimeSpan expiration =default)
        {
            await _cacheDb.StringSetAsync(
                key,
                JsonSerializer.Serialize(value),
                expiration
            );
        }

        public async Task KeyDeleteAsync(string key)
        {
            await _cacheDb.KeyDeleteAsync(key);
        }
    }

    public class RedisOptions
    {
        [Required(ErrorMessage = "Redis 连接字符串不能为空")]
        public string ConnectionString { get; set; } = "localhost:6379";
    }

    public static class RedisServiceExtension
    {
        public static void AddRedisService(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddOptions<RedisOptions>()
                .Bind(configuration.GetSection("Redis"))
                .ValidateDataAnnotations()
                .ValidateOnStart();
            services.AddSingleton<RedisService>();
            services.AddSingleton<ICacheService>(provider => provider.GetRequiredService<RedisService>());
        }
    }
}
