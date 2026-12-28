using TodoApi.Tests.Infrastructure;

namespace TodoApi.Tests;

public sealed class NotificationTests
{
    [Test]
    public async Task CompletingItemSendsNotification()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();
        var item = await app.CreateItem(list.Id, "Buy milk");

        await app.CompleteItem(item);

        Assert.That(app.Notifications.SentTexts, Is.EqualTo(new[] { "Buy milk is done" }));
    }

    [Test]
    public async Task CreatingItemSendsNoNotification()
    {
        await using var app = await TestApp.Create();
        var list = await app.CreateList();

        await app.CreateItem(list.Id);

        Assert.That(app.Notifications.SentTexts, Is.Empty);
    }
}
