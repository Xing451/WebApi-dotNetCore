using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace WebApplication1.Services
{
    public class RabbitMqService:IMQService,IHostedServiceInitializ
    {
        private IConnection? _connection;
        private RabbitMqOptions _options;
        private readonly ILogger<RabbitMqService> _logger;
        public RabbitMqService(IOptions<RabbitMqOptions> options,ILogger<RabbitMqService> logger)
        {
            _options = options.Value;
            _logger = logger;
        }
        public async Task InitializeAsync(CancellationToken cancellationToken)
        {
            var factory = new ConnectionFactory()
            {
                HostName = _options.HostName,
                Port = _options.Port,
                UserName = _options.UserName,
                Password = _options.Password
            };
            _connection =await factory.CreateConnectionAsync();
        }

        public async Task<IChannel> CreateChannelAsync(CancellationToken cancellationToken = default)
        {
            if (_connection == null || !_connection.IsOpen)
            {
                await InitializeAsync(cancellationToken);
            }

            if (_connection == null || !_connection.IsOpen)
            {
                throw new InvalidOperationException("RabbitMQ 连接未建立");
            }

            var channel = await _connection.CreateChannelAsync();
            _logger.LogDebug("创建 RabbitMQ Channel");
            return channel;
        }

        // 实现 IMessagePublisher
        public async Task PublishAsync<T>(string routingKey, T message, CancellationToken cancellationToken = default)
        {
            await PublishAsync("", routingKey, message, cancellationToken);
        }

        public async Task PublishAsync<T>(string exchange, string routingKey, T message, CancellationToken cancellationToken = default)
        {
            try
            {
                await using var channel = await CreateChannelAsync(cancellationToken);

                // 声明队列（如果使用默认交换机，可以在这里声明）
                if (string.IsNullOrEmpty(exchange))
                {
                    await channel.QueueDeclareAsync(
                        queue: routingKey,
                        durable: true,
                        exclusive: false,
                        autoDelete: false,
                        cancellationToken: cancellationToken);
                }

                var json = JsonSerializer.Serialize(message);
                var body = Encoding.UTF8.GetBytes(json);

                var properties = new BasicProperties
                {
                    ContentType = "application/json",
                    DeliveryMode = DeliveryModes.Persistent,
                    MessageId = Guid.NewGuid().ToString(),
                    Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                };

                await channel.BasicPublishAsync(
                    exchange: exchange,
                    routingKey: routingKey,
                    mandatory: false,
                    basicProperties: properties,
                    body: body,
                    cancellationToken: cancellationToken);

                _logger.LogDebug("消息发布成功，RoutingKey: {RoutingKey}, Type: {MessageType}",
                    routingKey, typeof(T).Name);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "消息发布失败，RoutingKey: {RoutingKey}", routingKey);
                throw;
            }
        }

        public IConnection Connection
        {
            get
            {
                return _connection
                    ?? throw new Exception("RabbitMQ未连接");
            }
        }
    }

    public class RabbitMqOptions
    {
        [Required(ErrorMessage = "RabbitMQ 主机名不能为空")]
        public string HostName { get; set; } = "localhost";

        [Range(1, 65535, ErrorMessage = "RabbitMQ 端口必须在 1-65535 之间")]
        public int Port { get; set; } = 5672;

        [Required(ErrorMessage = "RabbitMQ 用户名不能为空")]
        public string UserName { get; set; } = "guest";

        [Required(ErrorMessage = "RabbitMQ 密码不能为空")]
        public string Password { get; set; } = "guest";
    }

    public static class RabbitMqServiceExtension
    {
        public static void AddRabbitMqService(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddOptions<RabbitMqOptions>()
                .Bind(configuration.GetSection("RabbitMq"))
                .ValidateDataAnnotations()
                .ValidateOnStart();
            services.AddSingleton<RabbitMqService>();
            services.AddSingleton<IMQService>(provider => provider.GetRequiredService<RabbitMqService>());
        }
    }
}
