using System.Net;
using TodoApi.Data;
using TodoApi.Tests.Infrastructure;

namespace TodoApi.Tests;

public sealed class ItemSearchTests
{
    [Test]
    public async Task ItemsOfAllListsAreFoundWithoutFilters()
    {
        await using var app = await TestApp.Create();
        await CreateHomeAndWork(app);

        var items = await app.Get<ItemResponse[]>("/api/items");

        Assert.That(items.Select(i => i.Title), Is.EqualTo(new[] { "Buy milk", "Fix the door", "Send invoice", "Buy laptop" }));
    }

    [Test]
    [Arguments("Home", new[] { "Buy milk", "Fix the door" })]
    [Arguments("Work", new[] { "Send invoice", "Buy laptop" })]
    public async Task ItemsCanBeFilteredByList(string listName, string[] expectedItems)
    {
        await using var app = await TestApp.Create();
        await CreateHomeAndWork(app);
        var lists = await app.Get<ListResponse[]>($"/api/lists?search={listName}");

        var items = await app.Get<ItemResponse[]>($"/api/items?listId={lists.Single().Id}");

        Assert.That(items.Select(i => i.Title), Is.EqualTo(expectedItems));
    }

    [Test]
    public async Task NothingIsFoundInUnknownList()
    {
        await using var app = await TestApp.Create();
        await CreateHomeAndWork(app);

        Assert.That(await app.Get<ItemResponse[]>($"/api/items?listId={Guid.NewGuid()}"), Is.Empty);
    }

    [Test]
    [Arguments("milk", new[] { "Buy milk" })]
    [Arguments("buy", new[] { "Buy milk", "Buy laptop" })]
    [Arguments("THE", new[] { "Fix the door" })]
    [Arguments("i", new[] { "Buy milk", "Fix the door", "Send invoice" })]
    [Arguments("dentist", new string[0])]
    [Arguments("%", new string[0])]
    [Arguments("_", new string[0])]
    public async Task ItemsCanBeSearchedByPartOfTheirTitle(string search, string[] expectedItems)
    {
        await using var app = await TestApp.Create();
        await CreateHomeAndWork(app);

        var items = await app.Get<ItemResponse[]>($"/api/items?search={Uri.EscapeDataString(search)}");

        Assert.That(items.Select(i => i.Title), Is.EqualTo(expectedItems));
    }

    [Test]
    [Arguments(Priority.Low, new[] { "Fix the door" })]
    [Arguments(Priority.Normal, new[] { "Buy milk", "Buy laptop" })]
    [Arguments(Priority.High, new[] { "Send invoice" })]
    public async Task ItemsCanBeFilteredByPriority(Priority priority, string[] expectedItems)
    {
        await using var app = await TestApp.Create();
        await CreateHomeAndWork(app);

        var items = await app.Get<ItemResponse[]>($"/api/items?priority={priority}");

        Assert.That(items.Select(i => i.Title), Is.EqualTo(expectedItems));
    }

    [Test]
    [Arguments(true, new[] { "Buy milk" })]
    [Arguments(false, new[] { "Buy bread", "Buy butter" })]
    public async Task ItemsCanBeFilteredByTheirCompletion(bool completed, string[] expectedItems)
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var milk = await app.CreateItem(list.Id, "Buy milk");
        await app.CreateItem(list.Id, "Buy bread");
        await app.CreateItem(list.Id, "Buy butter");
        await app.CompleteItem(milk);

        var items = await app.Get<ItemResponse[]>($"/api/items?completed={completed}");

        Assert.That(items.Select(i => i.Title), Is.EqualTo(expectedItems));
    }

    [Test]
    [Arguments("shopping", new[] { "Buy milk", "Buy laptop" })]
    [Arguments("expensive", new[] { "Buy laptop" })]
    [Arguments("unused", new string[0])]
    [Arguments("unknown", new string[0])]
    public async Task ItemsCanBeFilteredByTag(string tag, string[] expectedItems)
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var milk = await app.CreateItem(list.Id, "Buy milk");
        var laptop = await app.CreateItem(list.Id, "Buy laptop");
        await app.CreateItem(list.Id, "Fix the door");
        await app.CreateTag("shopping");
        await app.CreateTag("expensive");
        await app.CreateTag("unused");
        await app.SetItemTags(milk.Id, "shopping");
        await app.SetItemTags(laptop.Id, "shopping", "expensive");

        var items = await app.Get<ItemResponse[]>($"/api/items?tag={tag}");

        Assert.That(items.Select(i => i.Title), Is.EqualTo(expectedItems));
    }

    [Test]
    [Arguments("2030-01-01", new string[0])]
    [Arguments("2030-01-02", new[] { "First" })]
    [Arguments("2030-01-10", new[] { "First" })]
    [Arguments("2030-01-11", new[] { "First", "Second" })]
    [Arguments("2099-12-31", new[] { "First", "Second" })]
    public async Task OnlyItemsDueBeforeTheDayAreFound(string dueBefore, string[] expectedItems)
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        await app.CreateItem(list.Id, "First", dueDate: new DateOnly(2030, 1, 1));
        await app.CreateItem(list.Id, "Second", dueDate: new DateOnly(2030, 1, 10));
        await app.CreateItem(list.Id, "Without due date");

        var items = await app.Get<ItemResponse[]>($"/api/items?dueBefore={dueBefore}");

        Assert.That(items.Select(i => i.Title), Is.EqualTo(expectedItems));
    }

    [Test]
    [Arguments("search=buy&priority=Normal", new[] { "Buy milk", "Buy laptop" })]
    [Arguments("search=buy&priority=High", new string[0])]
    [Arguments("search=door&completed=false", new[] { "Fix the door" })]
    [Arguments("priority=Normal&dueBefore=2030-06-01", new[] { "Buy milk" })]
    public async Task FiltersCanBeCombined(string query, string[] expectedItems)
    {
        await using var app = await TestApp.Create();
        await CreateHomeAndWork(app);

        var items = await app.Get<ItemResponse[]>($"/api/items?{query}");

        Assert.That(items.Select(i => i.Title), Is.EqualTo(expectedItems));
    }

    [Test]
    [Arguments(ItemSort.Created, new[] { "Buy milk", "Fix the door", "Send invoice", "Buy laptop" })]
    [Arguments(ItemSort.Priority, new[] { "Send invoice", "Buy milk", "Buy laptop", "Fix the door" })]
    [Arguments(ItemSort.DueDate, new[] { "Send invoice", "Buy milk", "Buy laptop", "Fix the door" })]
    public async Task ItemsCanBeSorted(ItemSort sort, string[] expectedItems)
    {
        await using var app = await TestApp.Create();
        await CreateHomeAndWork(app);

        var items = await app.Get<ItemResponse[]>($"/api/items?sort={sort}");

        Assert.That(items.Select(i => i.Title), Is.EqualTo(expectedItems));
    }

    [Test]
    [Arguments(1, 2, new[] { "Item 1", "Item 2" })]
    [Arguments(2, 2, new[] { "Item 3", "Item 4" })]
    [Arguments(3, 2, new[] { "Item 5" })]
    [Arguments(4, 2, new string[0])]
    [Arguments(1, 100, new[] { "Item 1", "Item 2", "Item 3", "Item 4", "Item 5" })]
    public async Task ItemsAreReturnedInPages(int page, int pageSize, string[] expectedItems)
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        for (var i = 1; i <= 5; i++)
        {
            await app.CreateItem(list.Id, $"Item {i}");
        }

        var items = await app.Get<ItemResponse[]>($"/api/items?page={page}&pageSize={pageSize}");

        Assert.That(items.Select(i => i.Title), Is.EqualTo(expectedItems));
    }

    [Test]
    [Arguments(1, new[] { "Send invoice", "Buy milk" })]
    [Arguments(2, new[] { "Buy laptop", "Fix the door" })]
    public async Task PagesKeepTheRequestedOrder(int page, string[] expectedItems)
    {
        await using var app = await TestApp.Create();
        await CreateHomeAndWork(app);

        var items = await app.Get<ItemResponse[]>($"/api/items?sort=Priority&pageSize=2&page={page}");

        Assert.That(items.Select(i => i.Title), Is.EqualTo(expectedItems));
    }

    [Test]
    public async Task PageHasTwentyItemsWhenItsSizeIsNotSent()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        for (var i = 1; i <= 21; i++)
        {
            await app.CreateItem(list.Id, $"Item {i}");
        }

        Assert.That(await app.Get<ItemResponse[]>("/api/items"), Has.Length.EqualTo(20));
    }

    [Test]
    public async Task FoundItemsHaveTheirTagsAndComments()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var milk = await app.CreateItem(list.Id, "Buy milk");
        await app.CreateItem(list.Id, "Buy bread");
        await app.CreateTag("shopping");
        await app.SetItemTags(milk.Id, "shopping");
        await app.AddComment(milk.Id);

        var items = await app.Get<ItemResponse[]>("/api/items");

        Assert.That(items.Select(i => i.Tags.Length), Is.EqualTo(new[] { 1, 0 }));
        Assert.That(items.Select(i => i.CommentCount), Is.EqualTo(new[] { 1, 0 }));
    }

    [Test]
    [Arguments("page=0")]
    [Arguments("page=-1")]
    [Arguments("pageSize=0")]
    [Arguments("pageSize=101")]
    [Arguments("page=first")]
    [Arguments("priority=Urgent")]
    [Arguments("completed=maybe")]
    [Arguments("listId=1")]
    [Arguments("dueBefore=tomorrow")]
    [Arguments("sort=Color")]
    public async Task InvalidFilterIsRefused(string query)
    {
        await using var app = await TestApp.Create();

        var response = await app.Client.GetAsync($"/api/items?{query}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    private static async Task CreateHomeAndWork(TestApp app)
    {
        var home = await app.CreateList("Home");
        await app.CreateItem(home.Id, "Buy milk", Priority.Normal, new DateOnly(2030, 5, 2));
        await app.CreateItem(home.Id, "Fix the door", Priority.Low);
        var work = await app.CreateList("Work");
        await app.CreateItem(work.Id, "Send invoice", Priority.High, new DateOnly(2030, 5, 1));
        await app.CreateItem(work.Id, "Buy laptop", Priority.Normal, new DateOnly(2030, 7, 1));
    }
}
