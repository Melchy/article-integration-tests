using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using TodoApi.Data;

namespace TodoApi.Endpoints;

public static class TagsEndpoints
{
    private const string AllTagsCacheKey = "all-tags";

    public static void MapTags(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/tags", Create);
        endpoints.MapGet("/api/tags", GetAll);
        endpoints.MapPut("/api/items/{itemId:guid}/tags", SetItemTags);
    }

    private static async Task<IResult> Create(CreateTagRequest request, TodoDbContext dbContext, IMemoryCache cache)
    {
        var name = request.Name.Trim().ToLowerInvariant();
        if (await dbContext.Tags.AnyAsync(t => t.Name == name))
        {
            return Results.Problem($"Tag '{name}' already exists.", statusCode: StatusCodes.Status409Conflict);
        }

        var tag = new Tag { Name = name };
        dbContext.Tags.Add(tag);
        await dbContext.SaveChangesAsync();
        cache.Remove(AllTagsCacheKey);

        return Results.Created("/api/tags", new TagResponse(tag.Id, tag.Name));
    }

    // Tags are shown on every page and change rarely, so they are cached.
    private static async Task<TagResponse[]> GetAll(TodoDbContext dbContext, IMemoryCache cache)
    {
        var tags = await cache.GetOrCreateAsync(AllTagsCacheKey, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
            return dbContext.Tags.OrderBy(t => t.Name).Select(t => new TagResponse(t.Id, t.Name)).ToArrayAsync();
        });
        return tags!;
    }

    private static async Task<IResult> SetItemTags(Guid itemId, SetItemTagsRequest request, TodoDbContext dbContext)
    {
        var item = await dbContext.Items.Include(i => i.Tags).SingleOrDefaultAsync(i => i.Id == itemId);
        if (item is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound);
        }

        var tags = await dbContext.Tags.Where(t => request.Tags.Contains(t.Name)).ToListAsync();
        var unknownTags = request.Tags.Except(tags.Select(t => t.Name)).ToArray();
        if (unknownTags.Length > 0)
        {
            return Results.Problem($"Unknown tags: {string.Join(", ", unknownTags)}.", statusCode: StatusCodes.Status400BadRequest);
        }

        item.Tags = tags;
        await dbContext.SaveChangesAsync();
        return Results.NoContent();
    }
}
