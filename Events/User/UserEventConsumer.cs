using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using WebApplication1.Services;

namespace WebApplication1.Events
{
    public class UserEventConsumer : BackgroundService
    {
        private readonly RabbitMqService _rabbit;
        private readonly ILogger<UserEventConsumer> _logger;

        public UserEventConsumer(
            RabbitMqService rabbit,
            ILogger<UserEventConsumer> logger)
        {
            _rabbit = rabbit;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // 等待 RabbitMQ 连接就绪
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await StartConsumer(stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogWarning(ex, "RabbitMQ 消费者异常断开，5 秒后重试...");
                    await Task.Delay(5000, stoppingToken);
                }
            }
        }

        private async Task StartConsumer(CancellationToken stoppingToken)
        {
            var channel = await _rabbit.Connection.CreateChannelAsync(cancellationToken: stoppingToken);

            await channel.QueueDeclareAsync(
                queue: "user.register",
                durable: true,
                exclusive: false,
                autoDelete: false,
                cancellationToken: stoppingToken);

            _logger.LogInformation("用户注册事件消费者已启动，等待消息...");

            var consumer = new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += async (sender, ea) =>
            {
                try
                {
                    var body = ea.Body.ToArray();
                    var json = Encoding.UTF8.GetString(body);
                    var message = JsonSerializer.Deserialize<UserRegisteredEvent>(json);

                    if (message != null)
                    {
                        _logger.LogInformation(
                            "收到用户注册事件: UserId={UserId}, Email={Email}",
                            message.UserId, message.Email);

                        await HandleUserRegisteredAsync(message);
                    }

                    await channel.BasicAckAsync(
                        ea.DeliveryTag,
                        multiple: false,
                        cancellationToken: stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "处理用户注册事件失败");

                    await channel.BasicNackAsync(
                        ea.DeliveryTag,
                        multiple: false,
                        requeue: true,
                        cancellationToken: stoppingToken);
                }
            };

            await channel.BasicConsumeAsync(
                queue: "user.register",
                autoAck: false,
                consumer: consumer,
                cancellationToken: stoppingToken);

            // 保持运行
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }

        /// <summary>
        /// 处理用户注册后续流程（扩展点）
        /// </summary>
        private Task HandleUserRegisteredAsync(UserRegisteredEvent userEvent)
        {
            // TODO: 发送欢迎邮件、发送短信验证、通知管理后台等
            _logger.LogInformation("用户 {UserId}({Email}) 注册后续流程处理完成",
                userEvent.UserId, userEvent.Email);
            return Task.CompletedTask;
        }
    }
}
