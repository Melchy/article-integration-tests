using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoApi.Data;

namespace TodoApi.Controllers;

[ApiController]
[Route("api/items/{itemId:guid}/comments")]
public sealed class CommentsController(TodoDbContext dbContext, TimeProvider timeProvider) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CommentResponse>> Add(Guid itemId, AddCommentRequest request)
    {
        if (!await dbContext.Items.AnyAsync(i => i.Id == itemId))
        {
            return NotFound();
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

        return Created(
            $"/api/items/{itemId}/comments",
            new CommentResponse(comment.Id, comment.Author, comment.Text, comment.CreatedAt));
    }

    [HttpGet]
    public async Task<ActionResult<CommentResponse[]>> GetAll(Guid itemId)
    {
        if (!await dbContext.Items.AnyAsync(i => i.Id == itemId))
        {
            return NotFound();
        }

        return await dbContext.Comments
            .Where(c => c.ItemId == itemId)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new CommentResponse(c.Id, c.Author, c.Text, c.CreatedAt))
            .ToArrayAsync();
    }
}
