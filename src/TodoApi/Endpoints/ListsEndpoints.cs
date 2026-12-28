using Microsoft.EntityFrameworkCore;
using TodoApi.Data;

namespace TodoApi.Endpoints;

public static class ListsEndpoints
{
    public static void MapLists(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/lists", Create);
        endpoints.MapGet("/api/lists", GetAll);
        endpoints.MapGet("/api/lists/{listId:guid}", Get);
        endpoints.MapPut("/api/lists/{listId:guid}", Update);
        endpoints.MapDelete("/api/lists/{listId:guid}", Delete);
    }

    private static async Task<IResult> Create(
        SaveListRequest request,
        TodoDbContext dbContext,
        TimeProvider timeProvider,
        ILogger<TodoList> logger)
    {
        if (await dbContext.Lists.AnyAsync(l => l.Name == request.Name))
        {
            return NameIsUsed(request.Name);
        }

        var list = new TodoList
        {
            Name = request.Name,
            Description = request.Description,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime,
        };
        dbContext.Lists.Add(list);
        await dbContext.SaveChangesAsync();
        logger.LogInformation("Created list {ListId}", list.Id);

        return Results.Created($"/api/lists/{list.Id}", new ListResponse(list.Id, list.Name, list.Description, 0, 0));
    }

    private static async Task<ListResponse[]> GetAll(string? search, TodoDbContext dbContext)
    {
        var lists = dbContext.Lists.AsQueryable();
        if (search is not null)
        {
            lists = lists.Where(l => l.Name.ToLower().Contains(search.ToLower()));
        }

        return await lists.OrderBy(l => l.CreatedAt).SelectResponse().ToArrayAsync();
    }

    private static async Task<IResult> Get(Guid listId, TodoDbContext dbContext)
    {
        var list = await dbContext.Lists.Where(l => l.Id == listId).SelectResponse().SingleOrDefaultAsync();
        return list is null ? Results.Problem(statusCode: StatusCodes.Status404NotFound) : Results.Ok(list);
    }

    private static async Task<IResult> Update(Guid listId, SaveListRequest request, TodoDbContext dbContext)
    {
        var list = await dbContext.Lists.FindAsync(listId);
        if (list is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound);
        }

        if (await dbContext.Lists.AnyAsync(l => l.Name == request.Name && l.Id != listId))
        {
            return NameIsUsed(request.Name);
        }

        list.Name = request.Name;
        list.Description = request.Description;
        await dbContext.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> Delete(Guid listId, TodoDbContext dbContext, ILogger<TodoList> logger)
    {
        var deletedLists = await dbContext.Lists.Where(l => l.Id == listId).ExecuteDeleteAsync();
        if (deletedLists == 0)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound);
        }

        logger.LogInformation("Deleted list {ListId}", listId);
        return Results.NoContent();
    }

    private static IResult NameIsUsed(string name)
    {
        return Results.Problem($"A list named '{name}' already exists.", statusCode: StatusCodes.Status409Conflict);
    }
}
