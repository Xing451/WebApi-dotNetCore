using WebApplication1.Models;
using WebApplication1.Services;
using WebApplication1.Validators;

namespace WebApplication1.EndPoints
{
    public class TodoEndPoint : IEndPoint
    {
        public void MapEndPoint(IEndpointRouteBuilder routeBuilder)
        {
            var rpcApi = routeBuilder.MapGroup("/todos")
                .RequireAuthorization();

            rpcApi.MapPost("/getAll", async (ITodoService todoService, HttpContext httpContext) =>
                (await todoService.GetAllAsync(httpContext.GetUserId())).ToHttpResult());

            rpcApi.MapGet("/getById/{id}", async (int id, ITodoService todoService, HttpContext httpContext) =>
                (await todoService.GetByIdAsync(id, httpContext.GetUserId())).ToHttpResult());

            rpcApi.MapPost("/create", async (CreateTodoRequest request, ITodoService todoService,
                HttpContext httpContext) =>
                (await todoService.CreateAsync(request, httpContext.GetUserId(), httpContext.GetUserGuid())).ToHttpResult())
                .WithValidation<CreateTodoRequest>();

            rpcApi.MapPost("/update", async (UpdateTodoRequest request, ITodoService todoService,
                HttpContext httpContext) =>
                (await todoService.UpdateAsync(request, httpContext.GetUserId())).ToHttpResult())
                .WithValidation<UpdateTodoRequest>();

            rpcApi.MapPost("/delete", async (DeleteTodoRequest request, ITodoService todoService,
                HttpContext httpContext) =>
                (await todoService.DeleteAsync(request.Id, httpContext.GetUserId())).ToHttpResult());
        }
    }
}
