using RabbitMQ.Client;

namespace WebApplication1.Services
{
    public interface IMQService
    {
        /// <summary>创建一个 Channel（发布与消费共用）。连接未建立或已断开时内部自动重连。</summary>
        Task<IChannel> CreateChannelAsync(CancellationToken cancellationToken = default);

        Task PublishAsync<T>(string exchange, string routingKey, T message, CancellationToken cancellationToken = default);
        Task PublishAsync<T>(string routingKey, T message, CancellationToken cancellationToken = default);
    }
}
