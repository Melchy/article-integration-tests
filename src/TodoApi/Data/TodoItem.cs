namespace TodoApi.Data;

public sealed class TodoItem
{
    public Guid Id { get; init; }
    public required Guid ListId { get; set; }
    public required string Title { get; set; }
    public Priority Priority { get; set; }
    public DateOnly? DueDate { get; set; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? CompletedAt { get; set; }

    public List<Tag> Tags { get; set; } = [];
    public List<Comment> Comments { get; } = [];
}
