using System.Net;
using System.Net.Http.Json;
using TodoApi.Tests.Infrastructure;

namespace TodoApi.Tests;

public sealed class ListTests
{
    [Test]
    [Arguments("Home", null)]
    [Arguments("Work", "Everything for the office")]
    [Arguments("Příliš žluťoučký kůň", "Úpěl ďábelské ódy")]
    [Arguments("買い物", "牛乳と卵")]
    [Arguments("It's \"quoted\" \\ and <b>bold</b>", "'; DROP TABLE \"Lists\"; --")]
    [Arguments("x", "")]
    public async Task CreatedListCanBeRead(string name, string? description)
    {
        await using var app = await TestApp.Create();

        var response = await app.Client.PostAsJsonAsync("/api/lists", new SaveListRequest(name, description));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var list = await app.Get<ListResponse>(response.Headers.Location!.ToString());
        Assert.That(list, Is.EqualTo(new ListResponse(list.Id, name, description, ItemCount: 0, CompletedItemCount: 0)));
    }

    [Test]
    [Arguments("")]
    [Arguments("   ")]
    [Arguments(null)]
    public async Task ListWithoutNameIsRefused(string? name)
    {
        await using var app = await TestApp.Create();

        var response = await app.Client.PostAsJsonAsync("/api/lists", new { name });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await app.Get<ListResponse[]>("/api/lists"), Is.Empty);
    }

    [Test]
    [Arguments(100, HttpStatusCode.Created)]
    [Arguments(101, HttpStatusCode.BadRequest)]
    [Arguments(5000, HttpStatusCode.BadRequest)]
    public async Task NameOfListHasAtMostHundredCharacters(int length, HttpStatusCode expectedStatus)
    {
        await using var app = await TestApp.Create();

        var response = await app.Client.PostAsJsonAsync("/api/lists", new SaveListRequest(new string('a', length)));

        Assert.That(response.StatusCode, Is.EqualTo(expectedStatus));
    }

    [Test]
    [Arguments(500, HttpStatusCode.Created)]
    [Arguments(501, HttpStatusCode.BadRequest)]
    public async Task DescriptionOfListHasAtMostFiveHundredCharacters(int length, HttpStatusCode expectedStatus)
    {
        await using var app = await TestApp.Create();

        var response = await app.Client.PostAsJsonAsync("/api/lists", new SaveListRequest("Home", new string('a', length)));

        Assert.That(response.StatusCode, Is.EqualTo(expectedStatus));
    }

    [Test]
    public async Task InvalidJsonIsRefused()
    {
        await using var app = await TestApp.Create();

        var body = new StringContent("{ \"name\": ", System.Text.Encoding.UTF8, "application/json");
        var response = await app.Client.PostAsync("/api/lists", body);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task TwoListsCanNotHaveTheSameName()
    {
        await using var app = await TestApp.Create();
        await app.CreateList("Home");

        var response = await app.Client.PostAsJsonAsync("/api/lists", new SaveListRequest("Home"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("already exists"));
        Assert.That(await app.Get<ListResponse[]>("/api/lists"), Has.Length.EqualTo(1));
    }

    [Test]
    public async Task NameOfDeletedListCanBeUsedAgain()
    {
        await using var app = await TestApp.Create();
        var deletedList = await app.CreateList("Home");
        await app.Client.DeleteAsync($"/api/lists/{deletedList.Id}");

        var newList = await app.CreateList("Home");

        Assert.That(newList.Id, Is.Not.EqualTo(deletedList.Id));
    }

    [Test]
    public async Task ThereAreNoListsAtTheBeginning()
    {
        await using var app = await TestApp.Create();

        Assert.That(await app.Get<ListResponse[]>("/api/lists"), Is.Empty);
    }

    [Test]
    public async Task ListsAreReturnedInTheOrderTheyWereCreated()
    {
        await using var app = await TestApp.Create();
        await app.CreateList("Work");
        await app.CreateList("Home");
        await app.CreateList("Garden");

        var lists = await app.Get<ListResponse[]>("/api/lists");

        Assert.That(lists.Select(l => l.Name), Is.EqualTo(new[] { "Work", "Home", "Garden" }));
    }

    [Test]
    [Arguments("home", new[] { "Home", "Home office" })]
    [Arguments("OFFICE", new[] { "Home office", "Office" })]
    [Arguments("e o", new[] { "Home office" })]
    [Arguments("garden", new string[0])]
    [Arguments("", new[] { "Home", "Home office", "Office" })]
    public async Task ListsCanBeSearchedByPartOfTheirName(string search, string[] expectedLists)
    {
        await using var app = await TestApp.Create();
        await app.CreateList("Home");
        await app.CreateList("Home office");
        await app.CreateList("Office");

        var lists = await app.Get<ListResponse[]>($"/api/lists?search={Uri.EscapeDataString(search)}");

        Assert.That(lists.Select(l => l.Name), Is.EqualTo(expectedLists));
    }

    [Test]
    [Arguments(0, 0)]
    [Arguments(1, 0)]
    [Arguments(1, 1)]
    [Arguments(3, 2)]
    public async Task ListKnowsHowManyItemsItHasAndHowManyAreCompleted(int itemCount, int completedCount)
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        for (var i = 0; i < itemCount; i++)
        {
            var item = await app.CreateItem(list.Id, $"Item {i}");
            if (i < completedCount)
            {
                await app.CompleteItem(item);
            }
        }

        var listWithItems = await app.Get<ListResponse>($"/api/lists/{list.Id}");

        Assert.That(listWithItems.ItemCount, Is.EqualTo(itemCount));
        Assert.That(listWithItems.CompletedItemCount, Is.EqualTo(completedCount));
    }

    [Test]
    public async Task ItemsOfOtherListsAreNotCounted()
    {
        await using var app = await TestApp.Create();
        var home = await app.CreateList("Home");
        var work = await app.CreateList("Work");
        await app.CreateItem(home.Id);
        await app.CreateItem(work.Id);
        await app.CreateItem(work.Id);

        var lists = await app.Get<ListResponse[]>("/api/lists");

        Assert.That(lists.Select(l => l.ItemCount), Is.EqualTo(new[] { 1, 2 }));
    }

    [Test]
    [Arguments("Household", "Home", null)]
    [Arguments("Home", "Home", "Only the description changes")]
    [Arguments("HOME", "Home", null)]
    public async Task ListCanBeChanged(string newName, string oldName, string? newDescription)
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList(oldName, "Old description");

        var response = await app.Client.PutAsJsonAsync($"/api/lists/{list.Id}", new SaveListRequest(newName, newDescription));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        var changedList = await app.Get<ListResponse>($"/api/lists/{list.Id}");
        Assert.That(changedList, Is.EqualTo(list with { Name = newName, Description = newDescription }));
    }

    [Test]
    public async Task ListCanNotBeRenamedToTheNameOfAnotherList()
    {
        await using var app = await TestApp.Create();
        await app.CreateList("Home");
        var work = await app.CreateList("Work");

        var response = await app.Client.PutAsJsonAsync($"/api/lists/{work.Id}", new SaveListRequest("Home"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That((await app.Get<ListResponse>($"/api/lists/{work.Id}")).Name, Is.EqualTo("Work"));
    }

    [Test]
    public async Task ListCanNotBeRenamedToAnEmptyName()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList("Home");

        var response = await app.Client.PutAsJsonAsync($"/api/lists/{list.Id}", new SaveListRequest(""));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await app.Get<ListResponse>($"/api/lists/{list.Id}")).Name, Is.EqualTo("Home"));
    }

    [Test]
    public async Task DeletedListDisappears()
    {
        await using var app = await TestApp.Create();
        var home = await app.CreateList("Home");
        await app.CreateList("Work");

        var response = await app.Client.DeleteAsync($"/api/lists/{home.Id}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        var lists = await app.Get<ListResponse[]>("/api/lists");
        Assert.That(lists.Select(l => l.Name), Is.EqualTo(new[] { "Work" }));
    }

    [Test]
    public async Task DeletingListDeletesItsItemsButNotItemsOfOtherLists()
    {
        await using var app = await TestApp.Create();
        var home = await app.CreateList("Home");
        var work = await app.CreateList("Work");
        await app.CreateItem(home.Id, "Buy milk");
        await app.CreateItem(work.Id, "Send invoice");

        await app.Client.DeleteAsync($"/api/lists/{home.Id}");

        var items = await app.Get<ItemResponse[]>("/api/items");
        Assert.That(items.Select(i => i.Title), Is.EqualTo(new[] { "Send invoice" }));
    }

    [Test]
    public async Task ListWithTaggedAndCommentedItemsCanBeDeleted()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id);
        await app.CreateTag("shopping");
        await app.SetItemTags(item.Id, "shopping");
        await app.AddComment(item.Id);

        await app.Client.DeleteAsync($"/api/lists/{list.Id}");

        var response = await app.Client.GetAsync($"/api/items/{item.Id}");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task ChangingListKeepsItsItems()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList("Home");
        await app.CreateItem(list.Id);

        await app.Client.PutAsJsonAsync($"/api/lists/{list.Id}", new SaveListRequest("Household"));

        var changedList = await app.Get<ListResponse>($"/api/lists/{list.Id}");
        Assert.That(changedList.ItemCount, Is.EqualTo(1));
    }

    [Test]
    public async Task DeletingItemLowersTheNumberOfItemsInItsList()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        await app.CreateItem(list.Id, "Buy milk");
        var bread = await app.CreateItem(list.Id, "Buy bread");
        await app.CompleteItem(bread);

        await app.Client.DeleteAsync($"/api/items/{bread.Id}");

        var changedList = await app.Get<ListResponse>($"/api/lists/{list.Id}");
        Assert.That(changedList.ItemCount, Is.EqualTo(1));
        Assert.That(changedList.CompletedItemCount, Is.Zero);
    }

    [Test]
    [Arguments("GET")]
    [Arguments("PUT")]
    [Arguments("DELETE")]
    public async Task UnknownListIsNotFound(string method)
    {
        await using var app = await TestApp.Create();
        await app.CreateList();

        var request = new HttpRequestMessage(new HttpMethod(method), $"/api/lists/{Guid.NewGuid()}")
        {
            Content = method == "PUT" ? JsonContent.Create(new SaveListRequest("Work")) : null,
        };
        var response = await app.Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task ListCanNotBeDeletedTwice()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        await app.Client.DeleteAsync($"/api/lists/{list.Id}");

        var response = await app.Client.DeleteAsync($"/api/lists/{list.Id}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task IdOfListHasToBeGuid()
    {
        await using var app = await TestApp.Create();

        var response = await app.Client.GetAsync("/api/lists/1");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
}
