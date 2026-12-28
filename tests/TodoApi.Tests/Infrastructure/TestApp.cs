namespace TodoApi.Tests.Infrastructure;

// The application under test: a database of the pool, its own host and a client calling it.
public sealed class TestApp : IAsyncDisposable
{
    private readonly TestDatabase _database;
    private readonly TodoApiFactory _factory;

    private TestApp(TestDatabase database, TodoApiFactory factory)
    {
        _database = database;
        _factory = factory;
        Client = factory.CreateClient();
    }

    public HttpClient Client { get; }

    public NotificationSenderMock Notifications => _factory.Notifications;

    public static async Task<TestApp> Create()
    {
        var database = await TestDatabasePool.Rent();
        var factory = new TodoApiFactory(database.ConnectionString, TestLog.OfCurrentTest);
        return new TestApp(database, factory);
    }

    public async ValueTask DisposeAsync()
    {
        await _factory.DisposeAsync();
        TestDatabasePool.Return(_database);
    }
}
