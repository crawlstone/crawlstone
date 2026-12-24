using System.Reflection;
using Crawlstone.Engine.Infrastructure.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Infrastructure.Settings.Support;

// The sample options without a host, over a configuration the test gives
public sealed class SampleSection : IDisposable
{
    private readonly ServiceProvider _services;

    public SampleSection(params (string Path, string Value)[] configured)
    {
        var values = configured.Select(item =>
            KeyValuePair.Create(RuntimeSettingsRegistration.KeyOf(item.Path), (string?)item.Value));

        Configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        _services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<IConfiguration>(Configuration)
            .AddSingleton<IValidateOptions<SampleOptions>, SampleOptionsValidation>()
            .AddRuntimeSettings(Assembly.GetExecutingAssembly())
            .BuildServiceProvider();
    }

    public IConfigurationRoot Configuration { get; }

    public SettingsCatalog Catalog => _services.GetRequiredService<SettingsCatalog>();

    public SettingsOverlay Overlay => _services.GetRequiredService<SettingsOverlay>();

    public IOptionsMonitor<SampleOptions> Monitor =>
        _services.GetRequiredService<IOptionsMonitor<SampleOptions>>();

    public IAsyncStartupValidator StartupValidator => _services.GetRequiredService<IAsyncStartupValidator>();

    public void Dispose() => _services.Dispose();
}
