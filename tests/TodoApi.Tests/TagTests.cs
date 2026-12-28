using System.Net;
using System.Net.Http.Json;
using TodoApi.Tests.Infrastructure;

namespace TodoApi.Tests;

public sealed class TagTests
{
    [Test]
    [Arguments("shopping", "shopping")]
    [Arguments("Shopping", "shopping")]
    [Arguments("  URGENT  ", "urgent")]
    [Arguments("ČESKÝ štítek", "český štítek")]
    [Arguments("c#", "c#")]
    public async Task NameOfTagIsTrimmedAndLowercase(string name, string expectedName)
    {
        await using var app = await TestApp.Create();

        var response = await app.Client.PostAsJsonAsync("/api/tags", new CreateTagRequest(name));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var tags = await app.Get<TagResponse[]>("/api/tags");
        Assert.That(tags.Select(t => t.Name), Is.EqualTo(new[] { expectedName }));
    }

    [Test]
    [Arguments("")]
    [Arguments("   ")]
    [Arguments(null)]
    public async Task TagWithoutNameIsRefused(string? name)
    {
        await using var app = await TestApp.Create();

        var response = await app.Client.PostAsJsonAsync("/api/tags", new { name });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await app.Get<TagResponse[]>("/api/tags"), Is.Empty);
    }

    [Test]
    [Arguments(50, HttpStatusCode.Created)]
    [Arguments(51, HttpStatusCode.BadRequest)]
    public async Task NameOfTagHasAtMostFiftyCharacters(int length, HttpStatusCode expectedStatus)
    {
        await using var app = await TestApp.Create();

        var response = await app.Client.PostAsJsonAsync("/api/tags", new CreateTagRequest(new string('a', length)));

        Assert.That(response.StatusCode, Is.EqualTo(expectedStatus));
    }

    [Test]
    [Arguments("shopping")]
    [Arguments("SHOPPING")]
    [Arguments(" shopping ")]
    public async Task TagCanNotBeCreatedTwice(string secondName)
    {
        await using var app = await TestApp.Create();
        await app.CreateTag("shopping");

        var response = await app.Client.PostAsJsonAsync("/api/tags", new CreateTagRequest(secondName));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await app.Get<TagResponse[]>("/api/tags"), Has.Length.EqualTo(1));
    }

    [Test]
    public async Task ThereAreNoTagsAtTheBeginning()
    {
        await using var app = await TestApp.Create();

        Assert.That(await app.Get<TagResponse[]>("/api/tags"), Is.Empty);
    }

    [Test]
    public async Task TagsAreSortedByName()
    {
        await using var app = await TestApp.Create();
        await app.CreateTag("work");
        await app.CreateTag("home");
        await app.CreateTag("garden");

        var tags = await app.Get<TagResponse[]>("/api/tags");

        Assert.That(tags.Select(t => t.Name), Is.EqualTo(new[] { "garden", "home", "work" }));
    }

    // The application caches the tags.
    [Test]
    public async Task NewTagIsReturnedAlsoWhenTagsWereReadBefore()
    {
        await using var app = await TestApp.Create();
        await app.CreateTag("home");
        await app.Get<TagResponse[]>("/api/tags");

        await app.CreateTag("work");

        var tags = await app.Get<TagResponse[]>("/api/tags");
        Assert.That(tags.Select(t => t.Name), Is.EqualTo(new[] { "home", "work" }));
    }

    // Tests sharing an application (or anything else living longer than a test) must not see the cache of each other.
    [Test]
    public async Task NextApplicationDoesNotSeeTagsCachedByThePreviousOne()
    {
        await using (var previousApp = await TestApp.Create())
        {
            await previousApp.CreateTag("home");
            Assert.That(await previousApp.Get<TagResponse[]>("/api/tags"), Has.Length.EqualTo(1));
        }

        await using var app = await TestApp.Create();

        Assert.That(await app.Get<TagResponse[]>("/api/tags"), Is.Empty);
    }

    [Test]
    [Arguments(new[] { "shopping" }, new[] { "shopping" })]
    [Arguments(new[] { "urgent", "shopping" }, new[] { "shopping", "urgent" })]
    [Arguments(new[] { "shopping", "shopping" }, new[] { "shopping" })]
    [Arguments(new string[0], new string[0])]
    public async Task ItemCanBeTagged(string[] tags, string[] expectedTags)
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var createdItem = await app.CreateItem(list.Id);
        await app.CreateTag("shopping");
        await app.CreateTag("urgent");

        var response = await app.Client.PutAsJsonAsync($"/api/items/{createdItem.Id}/tags", new SetItemTagsRequest(tags));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        var item = await app.Get<ItemResponse>($"/api/items/{createdItem.Id}");
        Assert.That(item.Tags, Is.EqualTo(expectedTags));
    }

    [Test]
    [Arguments]
    [Arguments("urgent")]
    [Arguments("shopping", "urgent")]
    public async Task NewTagsOfItemReplaceTheOldOnes(params string[] newTags)
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var createdItem = await app.CreateItem(list.Id);
        await app.CreateTag("shopping");
        await app.CreateTag("urgent");
        await app.SetItemTags(createdItem.Id, "shopping");

        await app.SetItemTags(createdItem.Id, newTags);

        var item = await app.Get<ItemResponse>($"/api/items/{createdItem.Id}");
        Assert.That(item.Tags, Is.EqualTo(newTags));
    }

    [Test]
    public async Task UnknownTagIsRefusedAndTagsOfItemStayTheSame()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var createdItem = await app.CreateItem(list.Id);
        await app.CreateTag("shopping");
        await app.SetItemTags(createdItem.Id, "shopping");

        var response = await app.Client.PutAsJsonAsync(
            $"/api/items/{createdItem.Id}/tags",
            new SetItemTagsRequest(["shopping", "unknown"]));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("Unknown tags: unknown."));
        var item = await app.Get<ItemResponse>($"/api/items/{createdItem.Id}");
        Assert.That(item.Tags, Is.EqualTo(new[] { "shopping" }));
    }

    [Test]
    public async Task ItemHasAtMostTenTags()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id);
        var tags = Enumerable.Range(1, 11).Select(i => $"tag{i}").ToArray();

        var response = await app.Client.PutAsJsonAsync($"/api/items/{item.Id}/tags", new SetItemTagsRequest(tags));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task TagCanBeUsedByMoreItems()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var milk = await app.CreateItem(list.Id, "Buy milk");
        var bread = await app.CreateItem(list.Id, "Buy bread");
        await app.CreateTag("shopping");
        await app.SetItemTags(milk.Id, "shopping");
        await app.SetItemTags(bread.Id, "shopping");

        await app.SetItemTags(milk.Id);

        var items = await app.Get<ItemResponse[]>("/api/items?tag=shopping");
        Assert.That(items.Select(i => i.Title), Is.EqualTo(new[] { "Buy bread" }));
    }
}
