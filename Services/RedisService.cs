using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace WebApplication1.Services
{
    public class RedisService
    {
        private IConnectionMultiplexer? _connection;

        public async Task InitializeAsync(RedisOptions options)
        {
            var config = ConfigurationOptions.Parse(options.ConnectionString);
            config.AbortOnConnectFail = false;
            config.ConnectTimeout = 5000;

            _connection = await ConnectionMultiplexer.ConnectAsync(config);
        }

        public IConnectionMultiplexer Connection
        {
            get
            {
                return _connection
                    ?? throw new Exception("Redis未连接");
            }
        }

        public IDatabase GetDatabase()
        {
            return Connection.GetDatabase();
        }
    }

    public class RedisOptions
    {
        [Required(ErrorMessage = "Redis 连接字符串不能为空")]
        public string ConnectionString { get; set; } = "localhost:6379";
    }

    public class RedisHostedService : IHostedService
    {
        private readonly RedisService _redis;
        private readonly RedisOptions _options;

        public RedisHostedService(
            RedisService redis,
            IOptions<RedisOptions> options)
        {
            _redis = redis;
            _options = options.Value;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            await _redis.InitializeAsync(_options);
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
