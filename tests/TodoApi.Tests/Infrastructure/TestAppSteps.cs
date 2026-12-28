using System.Net.Http.Json;
using TodoApi.Data;

namespace TodoApi.Tests.Infrastructure;

// The steps most tests start with. They call the API the same way its clients do.
public static class TestAppSteps
{
    public static async Task<ListResponse> CreateList(this TestApp app, string name = "Home", string? description = null)
    {
        var response = await app.Client.PostAsJsonAsync("/api/lists", new SaveListRequest(name, description));
        return await ReadResult<ListResponse>(response);
    }

    public static async Task<ItemResponse> CreateItem(
        this TestApp app,
        Guid listId,
        string title = "Buy milk",
        Priority priority = Priority.Normal,
        DateOnly? dueDate = null)
    {
        var response = await app.Client.PostAsJsonAsync(
            $"/api/lists/{listId}/items",
            new CreateItemRequest(title, priority, dueDate));
        return await ReadResult<ItemResponse>(response);
    }

    public static async Task CompleteItem(this TestApp app, ItemResponse item)
    {
        var response = await app.Client.PutAsJsonAsync(
            $"/api/items/{item.Id}",
            new UpdateItemRequest(item.Title, item.ListId, IsCompleted: true, item.Priority, item.DueDate));
        response.EnsureSuccessStatusCode();
    }

    public static async Task<TagResponse> CreateTag(this TestApp app, string name)
    {
        var response = await app.Client.PostAsJsonAsync("/api/tags", new CreateTagRequest(name));
        return await ReadResult<TagResponse>(response);
    }

    public static async Task SetItemTags(this TestApp app, Guid itemId, params string[] tags)
    {
        var response = await app.Client.PutAsJsonAsync($"/api/items/{itemId}/tags", new SetItemTagsRequest(tags));
        response.EnsureSuccessStatusCode();
    }

    public static async Task<CommentResponse> AddComment(
        this TestApp app,
        Guid itemId,
        string text = "Done tomorrow",
        string author = "Alice")
    {
        var response = await app.Client.PostAsJsonAsync($"/api/items/{itemId}/comments", new AddCommentRequest(author, text));
        return await ReadResult<CommentResponse>(response);
    }

    public static async Task<T> Get<T>(this TestApp app, string url)
    {
        return await ReadResult<T>(await app.Client.GetAsync(url));
    }

    public static async Task<T> ReadResult<T>(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            Assert.Fail($"{(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        }

        return (await response.Content.ReadFromJsonAsync<T>())!;
    }
}
