using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Crawlstone.Engine.Infrastructure.DemoData;

public static class DemoDataConfiguration
{
    /// <summary>
    /// Adds one feature's demo data; <c>--seed-demo</c> in Development writes all of them.
    /// </summary>
    public static IServiceCollection AddDemoData<T>(this IServiceCollection services)
        where T : class, IDemoData
    {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDemoData, T>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, DemoDataSeeder>());

        return services;
    }
}
