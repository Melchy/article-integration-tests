using System.Collections.Concurrent;

namespace TodoApi.Tests.Infrastructure;

// Databases todotest_pool_1, todotest_pool_2, ... There are only as many of them as tests running at once. They are never
// dropped, so the next run of the tests uses them again.
public static class TestDatabasePool
{
    private static readonly ConcurrentStack<TestDatabase> _freeDatabases = new();
    private static int _lastDatabaseNumber;

    public static async Task<TestDatabase> Rent()
    {
        if (!_freeDatabases.TryPop(out var database))
        {
            database = new TestDatabase($"todotest_pool_{Interlocked.Increment(ref _lastDatabaseNumber)}");
        }

        try
        {
            await database.Prepare();
            return database;
        }
        catch
        {
            Return(database);
            throw;
        }
    }

    public static void Return(TestDatabase database)
    {
        _freeDatabases.Push(database);
    }
}
