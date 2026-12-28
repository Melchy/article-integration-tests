using Microsoft.EntityFrameworkCore;
using TodoApi.Data;

namespace TodoApi.Endpoints;

public static class CommentsEndpoints
{
    public static void MapComments(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/items/{itemId:guid}/comments", Add);
        endpoints.MapGet("/api/items/{itemId:guid}/comments", GetAll);
    }

    private static async Task<IResult> Add(
        Guid itemId,
        AddCommentRequest request,
        TodoDbContext dbContext,
        TimeProvider timeProvider)
    {
        if (!await dbContext.Items.AnyAsync(i => i.Id == itemId))
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound);
        }

        var comment = new Comment
        {
            ItemId = itemId,
            Author = request.Author,
            Text = request.Text,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime,
        };
        dbContext.Comments.Add(comment);
        await dbContext.SaveChangesAsync();

        return Results.Created(
            $"/api/items/{itemId}/comments",
            new CommentResponse(comment.Id, comment.Author, comment.Text, comment.CreatedAt));
    }

    private static async Task<IResult> GetAll(Guid itemId, TodoDbContext dbContext)
    {
        if (!await dbContext.Items.AnyAsync(i => i.Id == itemId))
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound);
        }

        var comments = await dbContext.Comments
            .Where(c => c.ItemId == itemId)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new CommentResponse(c.Id, c.Author, c.Text, c.CreatedAt))
            .ToArrayAsync();
        return Results.Ok(comments);
    }
}
