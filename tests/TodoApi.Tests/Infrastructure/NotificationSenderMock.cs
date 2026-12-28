using System.Collections.Concurrent;

namespace TodoApi.Tests.Infrastructure;

// Remembers the notifications instead of sending them.
public sealed class NotificationSenderMock : INotificationSender, IResettableMock
{
    private readonly ConcurrentQueue<string> _sentTexts = new();

    public IReadOnlyCollection<string> SentTexts => _sentTexts;

    public Task Send(string text)
    {
        _sentTexts.Enqueue(text);
        return Task.CompletedTask;
    }

    public void Reset() => _sentTexts.Clear();
}
