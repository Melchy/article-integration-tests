using System.Net;
using System.Net.Http.Json;
using TodoApi.Data;
using TodoApi.Tests.Infrastructure;

namespace TodoApi.Tests;

public sealed class ItemTests
{
    [Test]
    [Arguments("Buy milk", Priority.Normal, null)]
    [Arguments("Pay rent", Priority.High, "2030-01-31")]
    [Arguments("Read a book", Priority.Low, "2024-02-29")]
    [Arguments("Koupit rohlíky 🥐", Priority.Low, null)]
    [Arguments("100 % \"done\" \\ <script>", Priority.High, null)]
    public async Task CreatedItemCanBeRead(string title, Priority priority, string? dueDateText)
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var dueDate = ParseDate(dueDateText);

        var response = await app.Client.PostAsJsonAsync(
            $"/api/lists/{list.Id}/items",
            new CreateItemRequest(title, priority, dueDate));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var item = await app.Get<ItemResponse>(response.Headers.Location!.ToString());
        Assert.That(item.ListId, Is.EqualTo(list.Id));
        Assert.That(item.Title, Is.EqualTo(title));
        Assert.That(item.Priority, Is.EqualTo(priority));
        Assert.That(item.DueDate, Is.EqualTo(dueDate));
    }

    [Test]
    public async Task NewItemIsNotCompletedAndHasNoTagsAndComments()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();

        var createdItem = await app.CreateItem(list.Id);

        var item = await app.Get<ItemResponse>($"/api/items/{createdItem.Id}");
        Assert.That(item.CompletedAt, Is.Null);
        Assert.That(item.Tags, Is.Empty);
        Assert.That(item.CommentCount, Is.Zero);
    }

    [Test]
    public async Task ItemHasNormalPriorityWhenNoneIsSent()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();

        var response = await app.Client.PostAsJsonAsync($"/api/lists/{list.Id}/items", new { title = "Buy milk" });

        var item = await TestAppSteps.ReadResult<ItemResponse>(response);
        Assert.That(item.Priority, Is.EqualTo(Priority.Normal));
    }

    [Test]
    [Arguments("")]
    [Arguments("  ")]
    [Arguments(null)]
    public async Task ItemWithoutTitleIsRefused(string? title)
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();

        var response = await app.Client.PostAsJsonAsync($"/api/lists/{list.Id}/items", new { title });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await app.Get<ItemResponse[]>("/api/items"), Is.Empty);
    }

    [Test]
    [Arguments(200, HttpStatusCode.Created)]
    [Arguments(201, HttpStatusCode.BadRequest)]
    public async Task TitleOfItemHasAtMostTwoHundredCharacters(int length, HttpStatusCode expectedStatus)
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();

        var response = await app.Client.PostAsJsonAsync(
            $"/api/lists/{list.Id}/items",
            new CreateItemRequest(new string('a', length)));

        Assert.That(response.StatusCode, Is.EqualTo(expectedStatus));
    }

    [Test]
    [Arguments("{ \"title\": \"Buy milk\", \"priority\": \"Urgent\" }")]
    [Arguments("{ \"title\": \"Buy milk\", \"dueDate\": \"tomorrow\" }")]
    [Arguments("{ \"title\": \"Buy milk\", \"dueDate\": \"2025-02-29\" }")]
    [Arguments("{ \"title\": 42 }")]
    [Arguments("[]")]
    public async Task ItemWithInvalidValuesIsRefused(string json)
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();

        var body = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        var response = await app.Client.PostAsync($"/api/lists/{list.Id}/items", body);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await app.Get<ItemResponse[]>("/api/items"), Is.Empty);
    }

    [Test]
    public async Task ItemCanNotBeCreatedInUnknownList()
    {
        await using var app = await TestApp.Create();

        var response = await app.Client.PostAsJsonAsync($"/api/lists/{Guid.NewGuid()}/items", new CreateItemRequest("Buy milk"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task TwoItemsCanHaveTheSameTitle()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();

        await app.CreateItem(list.Id, "Buy milk");
        await app.CreateItem(list.Id, "Buy milk");

        Assert.That(await app.Get<ItemResponse[]>("/api/items"), Has.Length.EqualTo(2));
    }

    [Test]
    [Arguments("Buy two milks", Priority.Normal, "2030-05-01")]
    [Arguments("Buy milk", Priority.High, "2030-05-01")]
    [Arguments("Buy milk", Priority.Low, "2030-05-02")]
    [Arguments("Buy milk", Priority.Normal, null)]
    public async Task ItemCanBeChanged(string title, Priority priority, string? dueDateText)
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id, "Buy milk", Priority.Normal, new DateOnly(2030, 5, 1));
        var dueDate = ParseDate(dueDateText);

        var response = await app.Client.PutAsJsonAsync(
            $"/api/items/{item.Id}",
            new UpdateItemRequest(title, list.Id, IsCompleted: false, priority, dueDate));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        var changedItem = await app.Get<ItemResponse>($"/api/items/{item.Id}");
        Assert.That(changedItem.Title, Is.EqualTo(title));
        Assert.That(changedItem.Priority, Is.EqualTo(priority));
        Assert.That(changedItem.DueDate, Is.EqualTo(dueDate));
    }

    [Test]
    public async Task ChangingItemDoesNotChangeOtherItems()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var milk = await app.CreateItem(list.Id, "Buy milk");
        var bread = await app.CreateItem(list.Id, "Buy bread");

        await app.Client.PutAsJsonAsync($"/api/items/{milk.Id}", new UpdateItemRequest("Buy butter", list.Id));

        var otherItem = await app.Get<ItemResponse>($"/api/items/{bread.Id}");
        Assert.That(otherItem.Title, Is.EqualTo("Buy bread"));
    }

    [Test]
    public async Task CompletedItemKnowsWhenItWasCompleted()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id);

        var response = await app.Client.PutAsJsonAsync(
            $"/api/items/{item.Id}",
            new UpdateItemRequest(item.Title, list.Id, IsCompleted: true));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        var completedItem = await app.Get<ItemResponse>($"/api/items/{item.Id}");
        Assert.That(completedItem.CompletedAt, Is.EqualTo(DateTime.UtcNow).Within(TimeSpan.FromMinutes(1)));
    }

    [Test]
    public async Task CompletingItemAgainKeepsTheTimeOfItsFirstCompletion()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id);
        await app.CompleteItem(item);
        var completedItem = await app.Get<ItemResponse>($"/api/items/{item.Id}");

        await app.CompleteItem(item);

        var itemCompletedTwice = await app.Get<ItemResponse>($"/api/items/{item.Id}");
        Assert.That(itemCompletedTwice.CompletedAt, Is.EqualTo(completedItem.CompletedAt));
    }

    [Test]
    public async Task CompletedItemCanBeReopened()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id);
        await app.CompleteItem(item);

        await app.Client.PutAsJsonAsync(
            $"/api/items/{item.Id}",
            new UpdateItemRequest(item.Title, list.Id, IsCompleted: false));

        var reopenedItem = await app.Get<ItemResponse>($"/api/items/{item.Id}");
        Assert.That(reopenedItem.CompletedAt, Is.Null);
    }

    [Test]
    public async Task ItemCanBeMovedToAnotherList()
    {
        await using var app = await TestApp.Create();
        var home = await app.CreateList("Home");
        var work = await app.CreateList("Work");
        var item = await app.CreateItem(home.Id);

        await app.Client.PutAsJsonAsync($"/api/items/{item.Id}", new UpdateItemRequest(item.Title, work.Id));

        var lists = await app.Get<ListResponse[]>("/api/lists");
        Assert.That(lists.Select(l => l.ItemCount), Is.EqualTo(new[] { 0, 1 }));
    }

    [Test]
    public async Task MovedItemKeepsItsTagsAndComments()
    {
        await using var app = await TestApp.Create();
        var home = await app.CreateList("Home");
        var work = await app.CreateList("Work");
        var item = await app.CreateItem(home.Id);
        await app.CreateTag("shopping");
        await app.SetItemTags(item.Id, "shopping");
        await app.AddComment(item.Id);

        await app.Client.PutAsJsonAsync($"/api/items/{item.Id}", new UpdateItemRequest(item.Title, work.Id));

        var movedItem = await app.Get<ItemResponse>($"/api/items/{item.Id}");
        Assert.That(movedItem.ListId, Is.EqualTo(work.Id));
        Assert.That(movedItem.Tags, Is.EqualTo(new[] { "shopping" }));
        Assert.That(movedItem.CommentCount, Is.EqualTo(1));
    }

    [Test]
    public async Task ItemCanNotBeMovedToUnknownList()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id);

        var response = await app.Client.PutAsJsonAsync(
            $"/api/items/{item.Id}",
            new UpdateItemRequest(item.Title, Guid.NewGuid()));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await app.Get<ItemResponse>($"/api/items/{item.Id}")).ListId, Is.EqualTo(list.Id));
    }

    [Test]
    [Arguments("")]
    [Arguments(null)]
    public async Task TitleOfItemCanNotBeRemoved(string? title)
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id, "Buy milk");

        var response = await app.Client.PutAsJsonAsync($"/api/items/{item.Id}", new { title, listId = list.Id });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await app.Get<ItemResponse>($"/api/items/{item.Id}")).Title, Is.EqualTo("Buy milk"));
    }

    [Test]
    public async Task CompletedItemKeepsItsTags()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var createdItem = await app.CreateItem(list.Id);
        await app.CreateTag("shopping");
        await app.SetItemTags(createdItem.Id, "shopping");

        await app.CompleteItem(createdItem);

        var item = await app.Get<ItemResponse>($"/api/items/{createdItem.Id}");
        Assert.That(item.Tags, Is.EqualTo(new[] { "shopping" }));
    }

    [Test]
    public async Task ItemCanNotBeDeletedTwice()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id);
        await app.Client.DeleteAsync($"/api/items/{item.Id}");

        var response = await app.Client.DeleteAsync($"/api/items/{item.Id}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task DeletedItemCanNotBeCompleted()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id);
        await app.Client.DeleteAsync($"/api/items/{item.Id}");

        var response = await app.Client.PutAsJsonAsync(
            $"/api/items/{item.Id}",
            new UpdateItemRequest(item.Title, list.Id, IsCompleted: true));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task DeletedItemDisappears()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var milk = await app.CreateItem(list.Id, "Buy milk");
        await app.CreateItem(list.Id, "Buy bread");

        var response = await app.Client.DeleteAsync($"/api/items/{milk.Id}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        var items = await app.Get<ItemResponse[]>("/api/items");
        Assert.That(items.Select(i => i.Title), Is.EqualTo(new[] { "Buy bread" }));
    }

    [Test]
    public async Task ItemWithTagsAndCommentsCanBeDeleted()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id);
        await app.CreateTag("shopping");
        await app.SetItemTags(item.Id, "shopping");
        await app.AddComment(item.Id);

        var response = await app.Client.DeleteAsync($"/api/items/{item.Id}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(await app.Get<TagResponse[]>("/api/tags"), Has.Length.EqualTo(1));
    }

    [Test]
    [Arguments("GET", "")]
    [Arguments("PUT", "")]
    [Arguments("DELETE", "")]
    [Arguments("PUT", "/tags")]
    [Arguments("GET", "/comments")]
    [Arguments("POST", "/comments")]
    public async Task UnknownItemIsNotFound(string method, string path)
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        object? body = (method, path) switch
        {
            ("PUT", "") => new UpdateItemRequest("Buy milk", list.Id),
            ("PUT", "/tags") => new SetItemTagsRequest([]),
            ("POST", "/comments") => new AddCommentRequest("Alice", "Hello"),
            _ => null,
        };

        var response = await app.Client.SendAsync(
            new HttpRequestMessage(new HttpMethod(method), $"/api/items/{Guid.NewGuid()}{path}")
            {
                Content = body is null ? null : JsonContent.Create(body),
            });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    private static DateOnly? ParseDate(string? date)
    {
        return date is null ? null : DateOnly.ParseExact(date, "yyyy-MM-dd");
    }
}
