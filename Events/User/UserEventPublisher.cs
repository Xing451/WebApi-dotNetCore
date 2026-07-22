using System.Text.Json;
using System.Text;
using WebApplication1.Services;
using System.Threading.Tasks;
using RabbitMQ.Client;

namespace WebApplication1.Events
{
    public class UserEventPublisher
    {

        private readonly RabbitMqService rabbit;
        public UserEventPublisher(
        RabbitMqService rabbit)
        {
            this.rabbit = rabbit;
        }



        public async Task Publish(UserRegisteredEvent message)
        {

            using var channel =await rabbit.Connection.CreateChannelAsync();

            await channel.QueueDeclareAsync(
                queue: "user.register",
                durable: true,
                exclusive: false,
                autoDelete: false
            );

            var json = JsonSerializer.Serialize(message);


            var body =
            Encoding.UTF8.GetBytes(json);



            await channel.BasicPublishAsync(
                exchange: "",
                routingKey: "user.register",
                body: body
            );


        }

    }
}
