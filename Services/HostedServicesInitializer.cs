namespace WebApplication1.Services
{
    /// <summary>
    /// 初始化所有实现了IHostedServiceInitializ接口的服务
    /// </summary>
    public class HostedServicesInitializer : IHostedService
    {
        private readonly IEnumerable<IHostedServiceInitializ> _hostedServices;
        private readonly ILogger<HostedServicesInitializer> _logger;

        public HostedServicesInitializer(IEnumerable<IHostedServiceInitializ> hostedServices, ILogger<HostedServicesInitializer> logger)
        {
            _hostedServices = hostedServices;
            _logger = logger;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            foreach (var service in _hostedServices)
            {
                try
                {
                    await service.InitializeAsync(cancellationToken);
                    _logger.LogInformation($"{service.GetType().Name} 初始化成功");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"{service.GetType().Name} 初始化失败");
                }
            }
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
