using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Respawn;
using TodoApi.Data;

namespace TodoApi.Tests.Infrastructure;

// Every test has its own database. It is never dropped, the next run of the test migrates and clears it.
public sealed class TestDatabase : IDisposable
{
    public string ConnectionString { get; } = TestConnectionString.ForDatabase(GetDatabaseName());

    public static async Task<TestDatabase> Create()
    {
        var database = new TestDatabase();
        await database.Migrate();
        await database.Clear();
        return database;
    }

    // No other test uses this database, so its connections are closed right away. Waiting until they are idle for long enough
    // is not sufficient: hundreds of databases used within a few seconds exhaust max_connections.
    public void Dispose()
    {
        using var connection = new NpgsqlConnection(ConnectionString);
        NpgsqlConnection.ClearPool(connection);
    }

    // The name of a test can be longer than the 63 characters PostgreSQL allows, its hash can not.
    private static string GetDatabaseName()
    {
        var testName = Encoding.UTF8.GetBytes(TestContext.CurrentContext.Test.FullName);
        return $"todotest_{Convert.ToHexStringLower(SHA256.HashData(testName))[..16]}";
    }

    private async Task Migrate()
    {
        var options = new DbContextOptionsBuilder<TodoDbContext>().UseNpgsql(ConnectionString).Options;
        await using var dbContext = new TodoDbContext(options);
        await dbContext.Database.MigrateAsync();
    }

    private async Task Clear()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        var respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            TablesToIgnore = ["__EFMigrationsHistory"],
        });
        await respawner.ResetAsync(connection);
    }
}
