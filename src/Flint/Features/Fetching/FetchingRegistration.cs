using System.Text;
using Flint.Features.Fetching.Addresses;
using Flint.Features.Fetching.Http;
using Flint.Features.Fetching.Politeness;
using Flint.Features.Fetching.Robots;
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

            services.AddFetchingOptions();
            services.AddFetchingNetwork();

            services.AddSingleton<RobotsPolicy>();
            services.AddSingleton<IFetchRung, HttpRung>();
            services.AddSingleton<IPageFetcher, PageFetcher>();
            services.ConfigureMarten(options => options.Schema.For<RobotsEntry>().Index(entry => entry.ExpiresAt));

            return services;
        }

        private void AddFetchingOptions()
        {
            services
                .AddOptions<FetchingOptions>()
                .BindConfiguration(FetchingOptions.Section)
                .ValidateDataAnnotations()
                .Validate(HasReadableHosts, "Flint:Fetching:AllowedPrivateHosts takes host names or host:port")
                .Validate(HasReadableAddresses, "Flint:Fetching:RefusedAddresses takes IP addresses or CIDR networks")
                .ValidateOnStart();

            services
                .AddOptions<EgressOptions>()
                .BindConfiguration(EgressOptions.Section)
                .Configure<IConfiguration>(TakeEnvironmentProxy)
                .Validate(options => options.IsValid, "Flint:Egress:SystemProxy takes the http or https URL of a proxy")
                .ValidateOnStart();
        }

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
        }
    }

    private static bool HasReadableHosts(FetchingOptions options) =>
        options.AllowedPrivateHosts.All(entry => AllowedHost.Parse(entry) is not null);

    private static bool HasReadableAddresses(FetchingOptions options) =>
        options.RefusedAddresses.All(entry => RefusedNetwork.Parse(entry) is not null);

    // Many tools take the variable without a scheme, which then means http
    private static void TakeEnvironmentProxy(EgressOptions options, IConfiguration configuration)
    {
        if (!string.IsNullOrEmpty(options.SystemProxy)) return;

        var proxy = configuration[EgressOptions.EnvironmentVariable];
        var isBare = !string.IsNullOrEmpty(proxy) && !proxy.Contains("://", StringComparison.Ordinal);
        options.SystemProxy = isBare ? $"http://{proxy}" : proxy;
    }
}
