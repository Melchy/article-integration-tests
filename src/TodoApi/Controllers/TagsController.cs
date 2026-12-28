using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using TodoApi.Data;

namespace TodoApi.Controllers;

[ApiController]
[Route("api")]
public sealed class TagsController(TodoDbContext dbContext, IMemoryCache cache) : ControllerBase
{
    private const string AllTagsCacheKey = "all-tags";

    [HttpPost("tags")]
    public async Task<ActionResult<TagResponse>> Create(CreateTagRequest request)
    {
        var name = request.Name.Trim().ToLowerInvariant();
        if (await dbContext.Tags.AnyAsync(t => t.Name == name))
        {
            return Problem($"Tag '{name}' already exists.", statusCode: StatusCodes.Status409Conflict);
        }

        var tag = new Tag { Name = name };
        dbContext.Tags.Add(tag);
        await dbContext.SaveChangesAsync();
        cache.Remove(AllTagsCacheKey);

        return Created("/api/tags", new TagResponse(tag.Id, tag.Name));
    }

    // Tags are shown on every page and change rarely, so they are cached.
    [HttpGet("tags")]
    public async Task<TagResponse[]> GetAll()
    {
        var tags = await cache.GetOrCreateAsync(AllTagsCacheKey, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
            return dbContext.Tags.OrderBy(t => t.Name).Select(t => new TagResponse(t.Id, t.Name)).ToArrayAsync();
        });
        return tags!;
    }

    [HttpPut("items/{itemId:guid}/tags")]
    public async Task<ActionResult> SetItemTags(Guid itemId, SetItemTagsRequest request)
    {
        var item = await dbContext.Items.Include(i => i.Tags).SingleOrDefaultAsync(i => i.Id == itemId);
        if (item is null)
        {
            return NotFound();
        }

        var tags = await dbContext.Tags.Where(t => request.Tags.Contains(t.Name)).ToListAsync();
        var unknownTags = request.Tags.Except(tags.Select(t => t.Name)).ToArray();
        if (unknownTags.Length > 0)
        {
            return Problem($"Unknown tags: {string.Join(", ", unknownTags)}.", statusCode: StatusCodes.Status400BadRequest);
        }

        item.Tags = tags;
        await dbContext.SaveChangesAsync();
        return NoContent();
    }
}
