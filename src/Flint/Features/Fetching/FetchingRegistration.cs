using System.Text;
using Flint.Features.Fetching.Addresses;
using Flint.Features.Fetching.Browsing;
using Flint.Features.Fetching.Gateway;
using Flint.Features.Fetching.Http;
using Flint.Features.Fetching.Ladder;
using Flint.Features.Fetching.Politeness;
using Flint.Features.Fetching.Robots;
using Flint.Features.Proxies.Checking;
using Flint.Infrastructure.Retention;
using Marten;

namespace Flint.Features.Fetching;

public static class FetchingRegistration
{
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
                .Validate(options => options.IsValid, "Flint:Egress:SystemProxy takes the http or https URL of a proxy")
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
                .Configure<IConfiguration>(TakeChromePath)
                .Validate(options => options.IsValid, $"{ChromeOptions.EnvironmentVariable} names no file")
                .ValidateOnStart();

            // After the gateway, so a shutdown ends Chrome first
            services.AddSingleton<BrowserPool>();
            services.AddSingleton<ContextProfile>();
            services.AddSingleton<BrowserRung>();
            services.AddSingleton(provider => new ChromeRecords(
                ChromeRecords.DefaultFolder, provider.GetRequiredService<ILogger<ChromeRecords>>()));

            services.AddHostedService(provider => provider.GetRequiredService<BrowserPool>());
        }
    }

    private static void TakeChromePath(ChromeOptions options, IConfiguration configuration) =>
        options.Path = configuration[ChromeOptions.EnvironmentVariable];

    // Many tools take the variable without a scheme, which then means http
    private static void TakeEnvironmentProxy(EgressOptions options, IConfiguration configuration)
    {
        if (!string.IsNullOrEmpty(options.SystemProxy)) return;

        var proxy = configuration[EgressOptions.EnvironmentVariable];
        var isBare = !string.IsNullOrEmpty(proxy) && !proxy.Contains("://", StringComparison.Ordinal);
        options.SystemProxy = isBare ? $"http://{proxy}" : proxy;
    }
}
