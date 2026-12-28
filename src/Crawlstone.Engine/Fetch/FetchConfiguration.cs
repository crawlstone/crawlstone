using System.Text;
using Crawlstone.Engine.Fetch.Addresses;
using Crawlstone.Engine.Fetch.Chrome;
using Crawlstone.Engine.Fetch.Gateway;
using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Politeness;
using Crawlstone.Engine.Fetch.Robots;
using Crawlstone.Engine.Fetch.Visits;
using Crawlstone.Engine.Infrastructure.Critterstack.Retention;
using Crawlstone.Engine.Infrastructure.Options;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Proxies;
using Marten;

namespace Crawlstone.Engine.Fetch;

public static class FetchConfiguration
{
    private const string Readiness = "ready";

    public static IServiceCollection AddFetch(this IServiceCollection services)
    {
        // The legacy charsets pages still declare
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        services.AddOptionsWithFluentValidation<FetchingOptions>(FetchingOptions.Section);
        services.AddEditableSection<FetchingOptions>(FetchingSection.Editable);

        services.AddEgressOptions();
        services.AddFetchingNetwork();
        services.AddBrowser();

        services.AddSingleton<SiteRobots>();
        services.AddSingleton<RobotsPolicy>();
        services.AddSingleton<HttpRung>();
        services.AddSingleton<LadderRungs>();
        services.AddSingleton<HostProfiles>();
        services.AddSingleton<ProxyConnections>();
        services.AddSingleton<IProxyTester, ProxyTester>();
        services.AddSingleton<IEgressProxies, PooledProxies>();
        services.AddSingleton<IPageFetcher, PageFetcher>();
        services.ConfigureMarten(options => options.Schema.For<HostProfile>().Index(profile => profile.Until));
        services.ConfigureMarten(options => options.Schema.For<RobotsEntry>().Index(entry => entry.ExpiresAt));
        services.AddRetention<HostProfile>(profile => profile.Until);
        services.AddRetention<RobotsEntry>(entry => entry.ExpiresAt);

        return services;
    }

    private static void AddEgressOptions(this IServiceCollection services)
    {
        services.AddOptionsWithFluentValidation<EgressOptions>(EgressOptions.Section);
        services
            .AddOptions<EgressOptions>()
            .Configure<IConfiguration>(TakeEnvironmentProxy);
    }

    private static void AddFetchingNetwork(this IServiceCollection services)
    {
        services.AddSingleton(new NetworkClock(TimeProvider.System));
        services.AddSingleton<IHostResolver, DnsHostResolver>();
        services.AddSingleton<IMachineAddresses, MachineAddresses>();
        services.AddSingleton<HostGate>();
        services.AddSingleton<BodyReader>();
        services.AddSingleton<RetryAfter>();
        services.AddSingleton<AddressGuard>();
        services.AddSingleton<HttpExchange>();
        services.AddSingleton<EgressNetwork>();
        services.AddSingleton<HttpEgressPool>();
        services.AddSingleton<RequestHeaders>();
        services.AddSingleton<RedirectFollower>();

        services.AddSingleton<EgressGateway>();
        services.AddHostedService(provider => provider.GetRequiredService<EgressGateway>());
    }

    private static void AddBrowser(this IServiceCollection services)
    {
        services.AddOptionsWithFluentValidation<BrowserSettings>(BrowserSettings.Section);
        services.AddEditableSection<BrowserSettings>(BrowserSection.Editable);

        services
            .AddOptions<ChromeOptions>()
            .Configure<IConfiguration>(TakeChrome)
            .ValidateFluentValidation()
            .ValidateOnStart();

        // After the gateway, so a shutdown ends Chrome first
        services.AddSingleton<ChromeStarter>();
        services.AddSingleton<BrowserPool>();
        services.AddSingleton<ContextProfile>();
        services.AddSingleton<BrowserRung>();
        services.AddSingleton(provider => new ChromeRecords(
            ChromeRecords.DefaultFolder, provider.GetRequiredService<ILogger<ChromeRecords>>()));

        services.AddHostedService(provider => provider.GetRequiredService<BrowserPool>());
        services
            .AddHealthChecks()
            .AddCheck<SandboxHealthCheck>("sandbox", tags: [Readiness]);
    }

    // Not bound with `BrowserSettings`, since the path has a variable of its own that the image sets
    private static void TakeChrome(ChromeOptions options, IConfiguration configuration)
    {
        options.Path = configuration[ChromeOptions.EnvironmentVariable];
        options.Sandbox = SandboxOf(configuration[ChromeOptions.SandboxKey]);
    }

    // What is no word of these becomes no value of the enum either, which the validation refuses
    private static ChromeSandbox SandboxOf(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return ChromeSandbox.Auto;

        return Enum.TryParse<ChromeSandbox>(text, ignoreCase: true, out var sandbox)
            ? sandbox
            : (ChromeSandbox)(-1);
    }

    // Many tools take the variable without a scheme, which then means http
    private static void TakeEnvironmentProxy(EgressOptions options, IConfiguration configuration)
    {
        if (!string.IsNullOrEmpty(options.SystemProxy)) return;

        var proxy = configuration[EgressOptions.EnvironmentVariable];
        var isBare = !string.IsNullOrEmpty(proxy) && !proxy.Contains("://", StringComparison.Ordinal);
        options.SystemProxy = isBare ? $"http://{proxy}" : proxy;
    }
}
