using Crawlstone.Ui.Overlays.Toasts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Crawlstone.Ui;

public static class UiRegistration
{
    /// <summary>
    /// Registers what the UI components inject: the toast service, one per circuit, and the system clock where the
    /// host registered no <see cref="TimeProvider"/> of its own.
    /// </summary>
    public static IServiceCollection AddUi(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<ToastService>();

        return services;
    }
}
