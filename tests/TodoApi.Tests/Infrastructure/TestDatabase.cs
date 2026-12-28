using Microsoft.EntityFrameworkCore;
using Npgsql;
using Respawn;
using TodoApi.Data;

namespace TodoApi.Tests.Infrastructure;

// Databases todotest_pool_1, todotest_pool_2, ... Each belongs to one host for its whole life. They are never dropped, so
// the next run of the tests uses them again.
public sealed class TestDatabase
{
    private static int _lastDatabaseNumber;

    private TestDatabase(string name)
    {
        ConnectionString = TestConnectionString.ForDatabase(name);
    }

    public string ConnectionString { get; }

    public static async Task<TestDatabase> Create()
    {
        var database = new TestDatabase($"todotest_pool_{Interlocked.Increment(ref _lastDatabaseNumber)}");
        await database.Migrate();
        return database;
    }

    public async Task Clear()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        var respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            TablesToIgnore = ["__EFMigrationsHistory"],

            // TRUNCATE, the default, creates new files for every table and index, also for the empty ones. Tests write
            // only a few rows, deleting them is faster.
            FormatDeleteStatement = table => $"DELETE FROM {table.GetFullName('"')};",
        });
        await respawner.ResetAsync(connection);
    }

    private async Task Migrate()
    {
        var options = new DbContextOptionsBuilder<TodoDbContext>().UseNpgsql(ConnectionString).Options;
        await using var dbContext = new TodoDbContext(options);
        await dbContext.Database.MigrateAsync();
    }
}
