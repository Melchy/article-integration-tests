namespace TodoApi.Data;

public sealed class Comment
{
    public Guid Id { get; init; }
    public required Guid ItemId { get; init; }
    public required string Author { get; init; }
    public required string Text { get; init; }
    public required DateTime CreatedAt { get; init; }
}
