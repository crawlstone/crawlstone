using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Testing.Fixtures;

// What a test sets before there is a host: the Engine is added once its settings are known, the services after it
internal sealed class HostSetup : IWebHostBuilder
{
    public Dictionary<string, string?> Settings { get; } = new(StringComparer.OrdinalIgnoreCase);

    public List<Action<IServiceCollection>> Services { get; } = [];

    public IWebHostBuilder UseSetting(string key, string? value)
    {
        Settings[key] = value;
        return this;
    }

    public string? GetSetting(string key) => Settings.GetValueOrDefault(key);

    public IWebHostBuilder ConfigureServices(Action<IServiceCollection> configureServices)
    {
        Services.Add(configureServices);
        return this;
    }

    public IWebHostBuilder ConfigureServices(Action<WebHostBuilderContext, IServiceCollection> configureServices) =>
        throw new NotSupportedException();

    public IWebHostBuilder ConfigureAppConfiguration(Action<WebHostBuilderContext, IConfigurationBuilder> configure) =>
        throw new NotSupportedException();

#pragma warning disable ASPDEPR008 // the interface still has it
    public IWebHost Build() => throw new NotSupportedException();
#pragma warning restore ASPDEPR008
}
