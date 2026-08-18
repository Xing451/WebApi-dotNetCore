namespace WebApplication1.Services
{
    public class EventConsumerHost : IHostedServiceInitializ
    {
        public async Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            await Task.CompletedTask;
        }
    }
}
