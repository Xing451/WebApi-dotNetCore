namespace WebApplication1.Services
{
    public interface IHostedServiceInitializ
    {
        Task InitializeAsync(CancellationToken cancellationToken = default);
    }
}
