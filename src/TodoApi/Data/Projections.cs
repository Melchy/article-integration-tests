namespace TodoApi.Data;

public static class Projections
{
    public static IQueryable<ListResponse> SelectResponse(this IQueryable<TodoList> lists)
    {
        return lists.Select(l => new ListResponse(
            l.Id,
            l.Name,
            l.Description,
            l.Items.Count,
            l.Items.Count(i => i.CompletedAt != null)));
    }

    public static IQueryable<ItemResponse> SelectResponse(this IQueryable<TodoItem> items)
    {
        return items.Select(i => new ItemResponse(
            i.Id,
            i.ListId,
            i.Title,
            i.Priority,
            i.DueDate,
            i.CompletedAt,
            i.Tags.OrderBy(t => t.Name).Select(t => t.Name).ToArray(),
            i.Comments.Count));
    }
}
