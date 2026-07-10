using System.Reflection;

namespace WebApplication1.EndPoints
{
    public static class EndPointExtensions
    {
        public static void AddEndPointsFromAssembly(this WebApplicationBuilder builder, Assembly assembly)
        {
            var endpointTypes = assembly
                .GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && typeof(IEndPoint).IsAssignableFrom(t));

            foreach (var type in endpointTypes)
            {
                var interfaces = type.GetInterfaces()
                    .Where(i => typeof(IEndPoint).IsAssignableFrom(i) && i != typeof(IEndPoint));

                builder.Services.AddScoped(typeof(IEndPoint), type);

                foreach (var @interface in interfaces)
                {
                    builder.Services.AddScoped(@interface, type);
                }
                builder.Services.AddScoped(type);
            }
        }
        public static void MapEndPointExtensions(this WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var endpoints = scope.ServiceProvider.GetServices<IEndPoint>();
            foreach (var endpoint in endpoints)
            {
                endpoint.MapEndPoint(app);
            }
        }
    }
}
