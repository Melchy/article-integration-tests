using Microsoft.EntityFrameworkCore;
using Npgsql;
using Respawn;
using TodoApi.Data;

namespace TodoApi.Tests.Infrastructure;

// A database of the pool, used by one test at a time.
public sealed class TestDatabase(string name)
{
    private bool _isMigrated;

    public string ConnectionString { get; } = TestConnectionString.ForDatabase(name);

    public async Task Prepare()
    {
        if (!_isMigrated)
        {
            await Migrate();
            _isMigrated = true;
        }

        await Clear();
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
