using System.Text;
using Crawlstone.Engine.Features.Fetching.Addresses;
using Crawlstone.Engine.Features.Fetching.Browsing;
using Crawlstone.Engine.Features.Fetching.Gateway;
using Crawlstone.Engine.Features.Fetching.Http;
using Crawlstone.Engine.Features.Fetching.Ladder;
using Crawlstone.Engine.Features.Fetching.Politeness;
using Crawlstone.Engine.Features.Fetching.Robots;
using Crawlstone.Engine.Features.Proxies.Checking;
using Crawlstone.Engine.Infrastructure.Retention;
using Marten;

namespace Crawlstone.Engine.Features.Fetching;

public static class FetchingRegistration
{
    private const string Readiness = "ready";

    private const string EgressProblem =
        $"{EgressOptions.Section}:SystemProxy, or {EgressOptions.EnvironmentVariable} where it is empty, must be the "
        + "http or https address of a proxy, such as http://proxy:3128";

    private const string SandboxProblem = $"{ChromeOptions.SandboxKey} must be auto, on or off";

    extension(IServiceCollection services)
    {
        public IServiceCollection AddFetching()
        {
            // The legacy charsets pages still declare
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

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

        private void AddEgressOptions() =>
            services
                .AddOptions<EgressOptions>()
                .BindConfiguration(EgressOptions.Section)
                .Configure<IConfiguration>(TakeEnvironmentProxy)
                .Validate(options => options.IsValid, EgressProblem)
                .ValidateOnStart();

        private void AddFetchingNetwork()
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

        private void AddBrowser()
        {
            services
                .AddOptions<ChromeOptions>()
                .Configure<IConfiguration>(TakeChrome)
                .Validate(options => options.IsValid, $"{ChromeOptions.EnvironmentVariable} names no file")
                .Validate(options => Enum.IsDefined(options.Sandbox), SandboxProblem)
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
    }

    // `Crawlstone:Browser` holds runtime settings, but these two are the server's and need a restart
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
