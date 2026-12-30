using Microsoft.EntityFrameworkCore;
using Npgsql;
using Respawn;
using TodoApi.Data;

namespace TodoApi.Tests.Infrastructure;

// Databases todotest_1, todotest_2, ... Each is locked for this test run (see TestDatabaseLock) and belongs to one host for
// its whole life. They are kept, so the next run of the tests uses them again.
public sealed class TestDatabase
{
    private TestDatabase(string name)
    {
        ConnectionString = TestConnectionString.ForDatabase(name);
    }

    public string ConnectionString { get; }

    public static async Task<TestDatabase> Create()
    {
        var database = new TestDatabase($"todotest_{await TestDatabaseLock.LockNextFreeDatabase()}");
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

        // The database was used by another branch and has a migration this code does not know, so its tables are different.
        var appliedMigrations = await dbContext.Database.GetAppliedMigrationsAsync();
        if (appliedMigrations.Except(dbContext.Database.GetMigrations()).Any())
        {
            await dbContext.Database.EnsureDeletedAsync();
        }

        await dbContext.Database.MigrateAsync();
    }
}
