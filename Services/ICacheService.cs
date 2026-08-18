using Microsoft.Extensions.Options;

namespace WebApplication1.Services
{
    public interface ICacheService
    {
        public Task<T?> GetAsync<T>(string key);

        public Task SetAsync<T>(string key,T value, TimeSpan expiration = default);

        public Task KeyDeleteAsync(string key);

    }
}
