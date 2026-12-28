using System.Runtime.CompilerServices;

namespace TodoApi.Tests.Infrastructure;

public static class HostConfiguration
{
    // Every host watches its configuration files for changes, which tests do not need. Hosts read this setting from the
    // environment variable when they start.
    [ModuleInitializer]
    public static void DoNotWatchConfigurationFiles()
    {
        Environment.SetEnvironmentVariable("DOTNET_hostBuilder__reloadConfigOnChange", "false");
    }
}
