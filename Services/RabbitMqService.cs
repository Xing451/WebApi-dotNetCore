using System.ComponentModel.DataAnnotations;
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
        [Required(ErrorMessage = "RabbitMQ 主机名不能为空")]
        public string HostName { get; set; } = "localhost";

        [Range(1, 65535, ErrorMessage = "RabbitMQ 端口必须在 1-65535 之间")]
        public int Port { get; set; } = 5672;

        [Required(ErrorMessage = "RabbitMQ 用户名不能为空")]
        public string UserName { get; set; } = "guest";

        [Required(ErrorMessage = "RabbitMQ 密码不能为空")]
        public string Password { get; set; } = "guest";
    }
}
