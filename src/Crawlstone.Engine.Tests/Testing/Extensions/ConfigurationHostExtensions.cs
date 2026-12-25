using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Testing.Extensions;

public static class ConfigurationHostExtensions
{
    // As a source that reloads would change it, for settings the dashboard doesn't edit
    public static void Reconfigure(this IAlbaHost host, string key, object value)
    {
        var configuration = host.Services.GetRequiredService<IConfiguration>();
        configuration[key] = Convert.ToString(value, CultureInfo.InvariantCulture);
        ((IConfigurationRoot)configuration).Reload();
    }
}
