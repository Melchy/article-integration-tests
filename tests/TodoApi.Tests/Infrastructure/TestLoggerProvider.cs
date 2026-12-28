using Microsoft.Extensions.Logging;

namespace TodoApi.Tests.Infrastructure;

// Writes everything the application logs to the log of the test.
public sealed class TestLoggerProvider(TestLog testLog) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new Logger(categoryName, testLog);

    public void Dispose()
    {
    }

    private sealed class Logger(string categoryName, TestLog testLog) : ILogger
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
            testLog.Add($"{logLevel} {categoryName}: {formatter(state, exception)} {exception}");
        }
    }
}
