using System.Collections.Concurrent;

namespace TodoApi.Tests.Infrastructure;

// Keeps what the application logged during a test in memory. It is written to the test output only when the test fails.
public sealed class TestLog
{
    private static readonly ConcurrentDictionary<string, TestLog> _logs = new();

    private readonly ConcurrentQueue<string> _lines = new();

    public static TestLog OfCurrentTest => _logs.GetOrAdd(TestContext.Current!.Id, _ => new TestLog());

    public void Add(string line) => _lines.Enqueue(line);

    [AfterEvery(HookType.Test)]
    public static void EndTest(TestContext context)
    {
        if (_logs.TryRemove(context.Id, out var log) && context.Execution.Result?.State == TestState.Failed)
        {
            context.Output.WriteLine(string.Join(Environment.NewLine, log._lines));
        }
    }
}
