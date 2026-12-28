using Microsoft.Extensions.DependencyInjection;

namespace TodoApi.Tests.Infrastructure;

// A mock lives as long as its host, so many tests use it one after another. It is reset before each of them.
public interface IResettableMock
{
    void Reset();
}

public static class ResettableMockExtensions
{
    // The only way mocks are registered, so a mock without Reset does not compile.
    public static void AddMock<TService, TMock>(this IServiceCollection services)
        where TService : class
        where TMock : class, TService, IResettableMock
    {
        services.AddSingleton<TMock>();
        services.AddSingleton<TService>(provider => provider.GetRequiredService<TMock>());
        services.AddSingleton<IResettableMock>(provider => provider.GetRequiredService<TMock>());
    }
}
