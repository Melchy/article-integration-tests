using Microsoft.Extensions.Logging;

namespace TodoApi.Tests.Infrastructure;

// Writes everything the application logs to the output of the test.
public sealed class TestOutputLoggerProvider(TextWriter testOutput) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new Logger(categoryName, testOutput);

    public void Dispose()
    {
    }

    private sealed class Logger(string categoryName, TextWriter testOutput) : ILogger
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
            testOutput.WriteLine($"{logLevel} {categoryName}: {formatter(state, exception)} {exception}");
        }
    }
}
