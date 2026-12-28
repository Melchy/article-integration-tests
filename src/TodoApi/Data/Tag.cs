namespace TodoApi.Data;

public sealed class Tag
{
    public Guid Id { get; init; }
    public required string Name { get; init; }

    public List<TodoItem> Items { get; } = [];
}
