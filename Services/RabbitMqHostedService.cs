using Microsoft.Extensions.Options;

namespace WebApplication1.Services
{
    public class RabbitMqHostedService
        : IHostedService
    {

        private readonly RabbitMqService _rabbit;
        private readonly RabbitMqOptions _options;


        public RabbitMqHostedService(
        RabbitMqService rabbit,
        IOptions<RabbitMqOptions> options)
        {
            _rabbit = rabbit;
            _options = options.Value;
        }



        public async Task StartAsync(
        CancellationToken cancellationToken)
        {

            await _rabbit.InitializeAsync(_options);

        }



        public Task StopAsync(
        CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

    }
}
