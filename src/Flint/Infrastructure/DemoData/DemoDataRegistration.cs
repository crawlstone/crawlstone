using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Flint.Infrastructure.DemoData;

public static class DemoDataRegistration
{
    extension(IServiceCollection services)
    {
        /// <summary>Adds one feature's demo data; `--seed-demo` in Development writes all of them.</summary>
        public IServiceCollection AddDemoData<T>()
            where T : class, IDemoData
        {
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IDemoData, T>());
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, DemoDataSeeder>());

            return services;
        }
    }
}
