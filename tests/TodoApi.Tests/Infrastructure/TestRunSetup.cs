namespace TodoApi.Tests.Infrastructure;

public static class TestRunSetup
{
    [After(HookType.Assembly)]
    public static async Task DisposeHosts()
    {
        await TestHostPool.DisposeHosts();
    }
}
