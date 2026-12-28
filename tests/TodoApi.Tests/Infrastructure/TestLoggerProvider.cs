using Microsoft.Extensions.Logging;

namespace TodoApi.Tests.Infrastructure;

// Writes everything the application logs to the log of the test which uses it now.
public sealed class TestLoggerProvider : ILoggerProvider
{
    public TestLog? TestLog { get; set; }

    public ILogger CreateLogger(string categoryName) => new Logger(categoryName, this);

    public void Dispose()
    {
    }

    private sealed class Logger(string categoryName, TestLoggerProvider provider) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            provider.TestLog?.Add($"{logLevel} {categoryName}: {formatter(state, exception)} {exception}");
        }
    }
}
