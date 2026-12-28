using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using TodoApi.Data;

namespace TodoApi.Endpoints;

public static class ItemsEndpoints
{
    public static void MapItems(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/lists/{listId:guid}/items", Create);
        endpoints.MapGet("/api/items", Search);
        endpoints.MapGet("/api/items/{itemId:guid}", Get);
        endpoints.MapPut("/api/items/{itemId:guid}", Update);
        endpoints.MapDelete("/api/items/{itemId:guid}", Delete);
    }

    private static async Task<IResult> Create(
        Guid listId,
        CreateItemRequest request,
        TodoDbContext dbContext,
        TimeProvider timeProvider,
        ILogger<TodoItem> logger)
    {
        if (!await dbContext.Lists.AnyAsync(l => l.Id == listId))
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound);
        }

        var item = new TodoItem
        {
            ListId = listId,
            Title = request.Title,
            Priority = request.Priority,
            DueDate = request.DueDate,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime,
        };
        dbContext.Items.Add(item);
        await dbContext.SaveChangesAsync();
        logger.LogInformation("Created item {ItemId} in list {ListId}", item.Id, listId);

        return Results.Created(
            $"/api/items/{item.Id}",
            new ItemResponse(item.Id, listId, item.Title, item.Priority, item.DueDate, CompletedAt: null, Tags: [], CommentCount: 0));
    }

    private static async Task<ItemResponse[]> Search(
        TodoDbContext dbContext,
        Guid? listId,
        bool? completed,
        Priority? priority,
        string? tag,
        string? search,
        DateOnly? dueBefore,
        ItemSort sort = ItemSort.Created,
        [Range(1, 1000)] int page = 1,
        [Range(1, 100)] int pageSize = 20)
    {
        var items = dbContext.Items.AsQueryable();
        if (listId is not null)
        {
            items = items.Where(i => i.ListId == listId);
        }

        if (completed is not null)
        {
            items = items.Where(i => i.CompletedAt != null == completed);
        }

        if (priority is not null)
        {
            items = items.Where(i => i.Priority == priority);
        }

        if (tag is not null)
        {
            items = items.Where(i => i.Tags.Any(t => t.Name == tag));
        }

        if (search is not null)
        {
            items = items.Where(i => i.Title.ToLower().Contains(search.ToLower()));
        }

        if (dueBefore is not null)
        {
            items = items.Where(i => i.DueDate < dueBefore);
        }

        var sortedItems = sort switch
        {
            ItemSort.DueDate => items.OrderBy(i => i.DueDate).ThenBy(i => i.CreatedAt),
            ItemSort.Priority => items.OrderByDescending(i => i.Priority).ThenBy(i => i.CreatedAt),
            _ => items.OrderBy(i => i.CreatedAt),
        };
        return await sortedItems.Skip((page - 1) * pageSize).Take(pageSize).SelectResponse().ToArrayAsync();
    }

    private static async Task<IResult> Get(Guid itemId, TodoDbContext dbContext)
    {
        var item = await dbContext.Items.Where(i => i.Id == itemId).SelectResponse().SingleOrDefaultAsync();
        return item is null ? Results.Problem(statusCode: StatusCodes.Status404NotFound) : Results.Ok(item);
    }

    private static async Task<IResult> Update(
        Guid itemId,
        UpdateItemRequest request,
        TodoDbContext dbContext,
        TimeProvider timeProvider,
        INotificationSender notificationSender)
    {
        var item = await dbContext.Items.FindAsync(itemId);
        if (item is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound);
        }

        if (!await dbContext.Lists.AnyAsync(l => l.Id == request.ListId))
        {
            return Results.Problem($"List {request.ListId} does not exist.", statusCode: StatusCodes.Status400BadRequest);
        }

        var isCompletedNow = request.IsCompleted && item.CompletedAt is null;
        item.ListId = request.ListId;
        item.Title = request.Title;
        item.Priority = request.Priority;
        item.DueDate = request.DueDate;
        item.CompletedAt = request.IsCompleted ? item.CompletedAt ?? timeProvider.GetUtcNow().UtcDateTime : null;
        await dbContext.SaveChangesAsync();
        if (isCompletedNow)
        {
            await notificationSender.Send($"{item.Title} is done");
        }

        return Results.NoContent();
    }

    private static async Task<IResult> Delete(Guid itemId, TodoDbContext dbContext, ILogger<TodoItem> logger)
    {
        var deletedItems = await dbContext.Items.Where(i => i.Id == itemId).ExecuteDeleteAsync();
        if (deletedItems == 0)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound);
        }

        logger.LogInformation("Deleted item {ItemId}", itemId);
        return Results.NoContent();
    }
}
