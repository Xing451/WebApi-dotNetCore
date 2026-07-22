using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace WebApplication1.Services
{
    public class RabbitMqService
    {
        private IConnection? _connection;
        public async Task InitializeAsync(
            RabbitMqOptions options)
        {

            var factory = new ConnectionFactory()
            {
                HostName = options.HostName,
                Port = options.Port,
                UserName = options.UserName,
                Password = options.Password
            };


            _connection =
                await factory.CreateConnectionAsync();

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
        public string HostName { get; set; } = "localhost";
        public int Port { get; set; } = 5672;
        public string UserName { get; set; } = "guest";
        public string Password { get; set; } = "guest";
    }
}
