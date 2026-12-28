using System.ComponentModel.DataAnnotations;
using TodoApi.Data;

namespace TodoApi;

public sealed record SaveListRequest(
    [Required, StringLength(100)] string Name,
    [StringLength(500)] string? Description = null);

public sealed record ListResponse(
    Guid Id,
    string Name,
    string? Description,
    int ItemCount,
    int CompletedItemCount);

public sealed record CreateItemRequest(
    [Required, StringLength(200)] string Title,
    Priority Priority = Priority.Normal,
    DateOnly? DueDate = null);

public sealed record UpdateItemRequest(
    [Required, StringLength(200)] string Title,
    Guid ListId,
    bool IsCompleted = false,
    Priority Priority = Priority.Normal,
    DateOnly? DueDate = null);

public sealed record ItemResponse(
    Guid Id,
    Guid ListId,
    string Title,
    Priority Priority,
    DateOnly? DueDate,
    DateTime? CompletedAt,
    string[] Tags,
    int CommentCount);

public enum ItemSort
{
    Created,
    DueDate,
    Priority,
}

public sealed record CreateTagRequest(
    [Required, StringLength(50)] string Name);

public sealed record SetItemTagsRequest(
    [Required, MaxLength(10)] string[] Tags);

public sealed record TagResponse(
    Guid Id,
    string Name);

public sealed record AddCommentRequest(
    [Required, StringLength(100)] string Author,
    [Required, StringLength(2000)] string Text);

public sealed record CommentResponse(
    Guid Id,
    string Author,
    string Text,
    DateTime CreatedAt);
