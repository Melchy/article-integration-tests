using Npgsql;

namespace TodoApi.Tests.Infrastructure;

// Picks databases no other test run is using, so the tests can run at the same time in several git worktrees, or several
// times in one. A database is locked by an advisory lock with its number until this process ends.
public static class TestDatabaseLock
{
    // Distinguishes our advisory locks from others on the server.
    private const int LockClassId = 1_404_519;

    private static readonly SemaphoreSlim _semaphore = new(1);
    private static int _lastDatabaseNumber;

    // One connection holds the locks of all databases of this run. PostgreSQL releases them when the connection is closed,
    // also when the process is killed.
    private static NpgsqlConnection? _connection;

    // Locks the first database no other test run uses and returns its number.
    public static async Task<int> LockNextFreeDatabase()
    {
        await _semaphore.WaitAsync();
        try
        {
            _connection ??= await OpenConnection();
            do
            {
                _lastDatabaseNumber++;
            }
            while (!await TryLock(_connection, _lastDatabaseNumber));

            return _lastDatabaseNumber;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    // Advisory locks are visible only within one database, so all test runs take them in the database postgres.
    private static async Task<NpgsqlConnection> OpenConnection()
    {
        var connection = new NpgsqlConnection(TestConnectionString.ForDatabase("postgres"));
        await connection.OpenAsync();
        return connection;
    }

    private static async Task<bool> TryLock(NpgsqlConnection connection, int databaseNumber)
    {
        await using var command = new NpgsqlCommand("SELECT pg_try_advisory_lock(@classId, @databaseNumber)", connection);
        command.Parameters.AddWithValue("classId", LockClassId);
        command.Parameters.AddWithValue("databaseNumber", databaseNumber);
        return await command.ExecuteScalarAsync() is true;
    }
}
