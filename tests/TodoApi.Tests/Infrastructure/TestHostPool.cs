using System.Collections.Concurrent;

namespace TodoApi.Tests.Infrastructure;

// Started hosts shared by the tests. A host is used by one test at a time, so there are only as many of them as tests
// running at once.
public static class TestHostPool
{
    private static readonly ConcurrentStack<TestHost> _freeHosts = new();

    public static async Task<TestHost> Rent()
    {
        if (!_freeHosts.TryPop(out var host))
        {
            host = await TestHost.Start();
        }

        await host.PrepareForTest();
        return host;
    }

    public static void Return(TestHost host)
    {
        _freeHosts.Push(host);
    }

    public static async Task DisposeHosts()
    {
        while (_freeHosts.TryPop(out var host))
        {
            await host.DisposeAsync();
        }
    }
}
