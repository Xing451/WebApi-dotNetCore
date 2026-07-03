namespace WebApplication1.EndPoints
{
    public static class EndPointExtensions
    {
        public static void AddEndPointExtensions(this WebApplicationBuilder builder)
        {
            builder.Services.AddTransient<IEndPoint, TodoEndPoint>();
        }
    }
}
