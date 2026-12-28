using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoApi.Data;

namespace TodoApi.Controllers;

[ApiController]
[Route("api/lists")]
public sealed class ListsController(
    TodoDbContext dbContext,
    TimeProvider timeProvider,
    ILogger<ListsController> logger) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ListResponse>> Create(SaveListRequest request)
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

        return Created($"/api/lists/{list.Id}", new ListResponse(list.Id, list.Name, list.Description, 0, 0));
    }

    [HttpGet]
    public async Task<ListResponse[]> GetAll(string? search)
    {
        var lists = dbContext.Lists.AsQueryable();
        if (search is not null)
        {
            lists = lists.Where(l => l.Name.ToLower().Contains(search.ToLower()));
        }

        return await lists.OrderBy(l => l.CreatedAt).SelectResponse().ToArrayAsync();
    }

    [HttpGet("{listId:guid}")]
    public async Task<ActionResult<ListResponse>> Get(Guid listId)
    {
        var list = await dbContext.Lists.Where(l => l.Id == listId).SelectResponse().SingleOrDefaultAsync();
        return list is null ? NotFound() : list;
    }

    [HttpPut("{listId:guid}")]
    public async Task<ActionResult> Update(Guid listId, SaveListRequest request)
    {
        var list = await dbContext.Lists.FindAsync(listId);
        if (list is null)
        {
            return NotFound();
        }

        if (await dbContext.Lists.AnyAsync(l => l.Name == request.Name && l.Id != listId))
        {
            return NameIsUsed(request.Name);
        }

        list.Name = request.Name;
        list.Description = request.Description;
        await dbContext.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{listId:guid}")]
    public async Task<ActionResult> Delete(Guid listId)
    {
        var deletedLists = await dbContext.Lists.Where(l => l.Id == listId).ExecuteDeleteAsync();
        if (deletedLists == 0)
        {
            return NotFound();
        }

        logger.LogInformation("Deleted list {ListId}", listId);
        return NoContent();
    }

    private ObjectResult NameIsUsed(string name)
    {
        return Problem($"A list named '{name}' already exists.", statusCode: StatusCodes.Status409Conflict);
    }
}
