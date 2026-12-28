using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoApi.Data;

namespace TodoApi.Controllers;

[ApiController]
[Route("api")]
public sealed class ItemsController(
    TodoDbContext dbContext,
    TimeProvider timeProvider,
    INotificationSender notificationSender,
    ILogger<ItemsController> logger) : ControllerBase
{
    [HttpPost("lists/{listId:guid}/items")]
    public async Task<ActionResult<ItemResponse>> Create(Guid listId, CreateItemRequest request)
    {
        if (!await dbContext.Lists.AnyAsync(l => l.Id == listId))
        {
            return NotFound();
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

        return Created(
            $"/api/items/{item.Id}",
            new ItemResponse(item.Id, listId, item.Title, item.Priority, item.DueDate, CompletedAt: null, Tags: [], CommentCount: 0));
    }

    [HttpGet("items")]
    public async Task<ItemResponse[]> Search(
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

    [HttpGet("items/{itemId:guid}")]
    public async Task<ActionResult<ItemResponse>> Get(Guid itemId)
    {
        var item = await dbContext.Items.Where(i => i.Id == itemId).SelectResponse().SingleOrDefaultAsync();
        return item is null ? NotFound() : item;
    }

    [HttpPut("items/{itemId:guid}")]
    public async Task<ActionResult> Update(Guid itemId, UpdateItemRequest request)
    {
        var item = await dbContext.Items.FindAsync(itemId);
        if (item is null)
        {
            return NotFound();
        }

        if (!await dbContext.Lists.AnyAsync(l => l.Id == request.ListId))
        {
            return Problem($"List {request.ListId} does not exist.", statusCode: StatusCodes.Status400BadRequest);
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

        return NoContent();
    }

    [HttpDelete("items/{itemId:guid}")]
    public async Task<ActionResult> Delete(Guid itemId)
    {
        var deletedItems = await dbContext.Items.Where(i => i.Id == itemId).ExecuteDeleteAsync();
        if (deletedItems == 0)
        {
            return NotFound();
        }

        logger.LogInformation("Deleted item {ItemId}", itemId);
        return NoContent();
    }
}
