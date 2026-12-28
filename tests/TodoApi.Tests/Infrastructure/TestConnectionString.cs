using Npgsql;

namespace TodoApi.Tests.Infrastructure;

public static class TestConnectionString
{
    private static readonly string _server =
        Environment.GetEnvironmentVariable("TestConnectionString")
        ?? "Host=127.0.0.1;Port=5432;Username=postgres;Password=123456;GSS Encryption Mode=Disable";

    // Every database has its own connection pool. Idle connections are closed soon, otherwise the pools of many databases
    // would use up max_connections of the server.
    // Tests send the same commands again and again, so Npgsql prepares those it sees for the second time.
    private const string Settings =
        "Connection Idle Lifetime=5;Connection Pruning Interval=1;Max Auto Prepare=200;Auto Prepare Min Usages=2";

    public static string ForDatabase(string databaseName)
    {
        return new NpgsqlConnectionStringBuilder($"{_server};{Settings}") { Database = databaseName }.ConnectionString;
    }
}
