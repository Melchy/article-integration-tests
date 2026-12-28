using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace TodoApi.Tests.Infrastructure;

public sealed class TodoApiFactory(string connectionString, TextWriter testOutput) : WebApplicationFactory<Program>
{
    public NotificationSenderMock Notifications { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Todo", connectionString);
        builder.ConfigureTestServices(services => services.AddSingleton<INotificationSender>(Notifications));
        builder.ConfigureLogging(logging =>
        {
            logging.ClearProviders();
            logging.AddProvider(new TestOutputLoggerProvider(testOutput));
        });
    }
}
