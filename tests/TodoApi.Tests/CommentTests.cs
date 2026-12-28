using System.Net;
using System.Net.Http.Json;
using TodoApi.Tests.Infrastructure;

namespace TodoApi.Tests;

public sealed class CommentTests
{
    [Test]
    [Arguments("Alice", "Done tomorrow")]
    [Arguments("Bob", "Two\nlines")]
    [Arguments("Žofie", "Hotovo 👍")]
    [Arguments("O'Brien", "'quoted' \"text\"")]
    public async Task AddedCommentCanBeRead(string author, string text)
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id);

        var response = await app.Client.PostAsJsonAsync($"/api/items/{item.Id}/comments", new AddCommentRequest(author, text));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var comments = await app.Get<CommentResponse[]>($"/api/items/{item.Id}/comments");
        Assert.That(comments.Single().Author, Is.EqualTo(author));
        Assert.That(comments.Single().Text, Is.EqualTo(text));
        Assert.That(comments.Single().CreatedAt, Is.EqualTo(DateTime.UtcNow).Within(TimeSpan.FromMinutes(1)));
    }

    [Test]
    public async Task NewItemHasNoComments()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id);

        Assert.That(await app.Get<CommentResponse[]>($"/api/items/{item.Id}/comments"), Is.Empty);
    }

    [Test]
    public async Task CommentsAreReturnedFromTheOldest()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id);
        await app.AddComment(item.Id, "Who buys it?", "Alice");
        await app.AddComment(item.Id, "Me", "Bob");
        await app.AddComment(item.Id, "Thanks", "Alice");

        var comments = await app.Get<CommentResponse[]>($"/api/items/{item.Id}/comments");

        Assert.That(comments.Select(c => c.Text), Is.EqualTo(new[] { "Who buys it?", "Me", "Thanks" }));
    }

    [Test]
    public async Task CommentsOfOtherItemsAreNotReturned()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var milk = await app.CreateItem(list.Id, "Buy milk");
        var bread = await app.CreateItem(list.Id, "Buy bread");
        await app.AddComment(milk.Id, "Two liters");
        await app.AddComment(bread.Id, "One loaf");

        var comments = await app.Get<CommentResponse[]>($"/api/items/{milk.Id}/comments");

        Assert.That(comments.Select(c => c.Text), Is.EqualTo(new[] { "Two liters" }));
    }

    [Test]
    [Arguments(1)]
    [Arguments(3)]
    public async Task ItemKnowsHowManyCommentsItHas(int commentCount)
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id);
        for (var i = 0; i < commentCount; i++)
        {
            await app.AddComment(item.Id, $"Comment {i}");
        }

        var items = await app.Get<ItemResponse[]>("/api/items");

        Assert.That(items.Single().CommentCount, Is.EqualTo(commentCount));
    }

    [Test]
    [Arguments("", "Done tomorrow")]
    [Arguments("Alice", "")]
    [Arguments("Alice", "   ")]
    [Arguments(null, "Done tomorrow")]
    [Arguments("Alice", null)]
    public async Task CommentWithoutAuthorOrTextIsRefused(string? author, string? text)
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id);

        var response = await app.Client.PostAsJsonAsync($"/api/items/{item.Id}/comments", new { author, text });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await app.Get<CommentResponse[]>($"/api/items/{item.Id}/comments"), Is.Empty);
    }

    [Test]
    [Arguments(100, 2000, HttpStatusCode.Created)]
    [Arguments(101, 2000, HttpStatusCode.BadRequest)]
    [Arguments(100, 2001, HttpStatusCode.BadRequest)]
    public async Task LengthOfCommentIsLimited(int authorLength, int textLength, HttpStatusCode expectedStatus)
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id);

        var response = await app.Client.PostAsJsonAsync(
            $"/api/items/{item.Id}/comments",
            new AddCommentRequest(new string('a', authorLength), new string('b', textLength)));

        Assert.That(response.StatusCode, Is.EqualTo(expectedStatus));
    }

    [Test]
    public async Task CompletedItemCanBeCommented()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id);
        await app.CompleteItem(item);

        await app.AddComment(item.Id, "It was easy");

        var commentedItem = await app.Get<ItemResponse>($"/api/items/{item.Id}");
        Assert.That(commentedItem.CommentCount, Is.EqualTo(1));
        Assert.That(commentedItem.CompletedAt, Is.Not.Null);
    }

    [Test]
    public async Task ItemWithCommentsCanBeCommentedByTheSameAuthorAgain()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id);
        await app.AddComment(item.Id, "Same text", "Alice");

        await app.AddComment(item.Id, "Same text", "Alice");

        var comments = await app.Get<CommentResponse[]>($"/api/items/{item.Id}/comments");
        Assert.That(comments.Select(c => c.Id), Is.Unique);
        Assert.That(comments, Has.Length.EqualTo(2));
    }

    [Test]
    public async Task CommentsOfDeletedItemAreNotFound()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id);
        await app.AddComment(item.Id);

        await app.Client.DeleteAsync($"/api/items/{item.Id}");

        var response = await app.Client.GetAsync($"/api/items/{item.Id}/comments");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
}
