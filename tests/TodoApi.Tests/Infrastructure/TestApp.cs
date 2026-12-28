using Microsoft.Extensions.DependencyInjection;

namespace TodoApi.Tests.Infrastructure;

// The application under test: a started host rented from the pool and a client calling it.
public sealed class TestApp : IAsyncDisposable
{
    private readonly TestHost _host;

    private TestApp(TestHost host)
    {
        _host = host;
        Client = host.CreateClient();
    }

    public HttpClient Client { get; }

    public NotificationSenderMock Notifications => _host.Services.GetRequiredService<NotificationSenderMock>();

    public static async Task<TestApp> Create()
    {
        return new TestApp(await TestHostPool.Rent());
    }

    public ValueTask DisposeAsync()
    {
        Client.Dispose();
        TestHostPool.Return(_host);
        return ValueTask.CompletedTask;
    }
}
