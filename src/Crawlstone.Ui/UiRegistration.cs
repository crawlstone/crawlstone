using Crawlstone.Ui.Overlays.Toasts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Crawlstone.Ui;

public static class UiRegistration
{
    /// <summary>
    /// Registers what the UI components inject: the toast service and, unless the host has one, the system clock.
    /// </summary>
    public static IServiceCollection AddUi(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<ToastService>();

        return services;
    }
}
