namespace TodoApi.Data;

public sealed class TodoList
{
    public Guid Id { get; init; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public required DateTime CreatedAt { get; init; }

    public List<TodoItem> Items { get; } = [];
}
