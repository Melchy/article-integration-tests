using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace TodoApi.Tests.Infrastructure;

// The application running in tests, with a database of its own for its whole life. It is used by one test at a time and
// cleared before each of them.
public sealed class TestHost : WebApplicationFactory<Program>
{
    private readonly TestDatabase _database;
    private readonly TestLoggerProvider _loggerProvider = new();

    private TestHost(TestDatabase database)
    {
        _database = database;
    }

    public static async Task<TestHost> Start()
    {
        var host = new TestHost(await TestDatabase.Create());
        host.StartServer();
        return host;
    }

    // Everything that lives longer than a request has to be cleared here, otherwise a test sees what the previous test
    // left behind. Every new singleton with a state belongs here too.
    public async Task PrepareForTest()
    {
        await _database.Clear();
        ((MemoryCache)Services.GetRequiredService<IMemoryCache>()).Clear();
        foreach (var mock in Services.GetServices<IResettableMock>())
        {
            mock.Reset();
        }

        _loggerProvider.TestLog = TestLog.OfCurrentTest;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Todo", _database.ConnectionString);
        builder.ConfigureTestServices(services => services.AddMock<INotificationSender, NotificationSenderMock>());
        builder.ConfigureLogging(logging =>
        {
            logging.ClearProviders();
            logging.AddProvider(_loggerProvider);
        });
    }
}
