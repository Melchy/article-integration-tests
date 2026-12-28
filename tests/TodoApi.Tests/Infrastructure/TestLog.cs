using System.Collections.Concurrent;
using NUnit.Framework.Interfaces;
using TodoApi.Tests.Infrastructure;

[assembly: WriteLogOfFailedTest]

namespace TodoApi.Tests.Infrastructure;

// Keeps what the application logged during a test in memory.
public sealed class TestLog
{
    private static readonly ConcurrentDictionary<string, TestLog> _logs = new();

    private readonly ConcurrentQueue<string> _lines = new();

    public static TestLog OfCurrentTest => _logs.GetOrAdd(TestContext.CurrentContext.Test.ID, _ => new TestLog());

    public void Add(string line) => _lines.Enqueue(line);

    public static void EndTest(bool writeLog)
    {
        if (_logs.TryRemove(TestContext.CurrentContext.Test.ID, out var log) && writeLog)
        {
            TestContext.Out.WriteLine(string.Join(Environment.NewLine, log._lines));
        }
    }
}

// Writing the logs of all tests to the test output is slow and nobody reads the logs of tests which passed.
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class WriteLogOfFailedTestAttribute : Attribute, ITestAction
{
    public ActionTargets Targets => ActionTargets.Test;

    public void BeforeTest(ITest test)
    {
    }

    public void AfterTest(ITest test)
    {
        TestLog.EndTest(writeLog: TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed);
    }
}
