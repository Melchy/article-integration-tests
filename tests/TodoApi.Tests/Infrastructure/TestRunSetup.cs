using TodoApi.Tests.Infrastructure;

namespace TodoApi.Tests;

[SetUpFixture]
public sealed class TestRunSetup
{
    [OneTimeTearDown]
    public async Task DisposeHosts()
    {
        await TestHostPool.DisposeHosts();
    }
}
