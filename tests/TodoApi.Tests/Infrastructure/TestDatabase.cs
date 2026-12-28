using Microsoft.EntityFrameworkCore;
using TodoApi.Data;

namespace TodoApi.Tests.Infrastructure;

// A new database for every test, dropped when the test ends.
public sealed class TestDatabase : IAsyncDisposable
{
    public string ConnectionString { get; } = TestConnectionString.ForDatabase($"todotest_{Guid.NewGuid():N}");

    public static async Task<TestDatabase> Create()
    {
        var database = new TestDatabase();
        await using var dbContext = database.CreateDbContext();
        await dbContext.Database.MigrateAsync();
        return database;
    }

    public async ValueTask DisposeAsync()
    {
        await using var dbContext = CreateDbContext();
        await dbContext.Database.EnsureDeletedAsync();
    }

    private TodoDbContext CreateDbContext()
    {
        return new TodoDbContext(new DbContextOptionsBuilder<TodoDbContext>().UseNpgsql(ConnectionString).Options);
    }
}
