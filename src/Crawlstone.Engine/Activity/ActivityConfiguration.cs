using Crawlstone.Engine.Activity.Demo;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Activity.Queries;
using Crawlstone.Engine.Activity.Summary;
using Crawlstone.Engine.Infrastructure.Critterstack.Retention;
using Crawlstone.Engine.Infrastructure.DemoData;
using Crawlstone.Engine.Settings.Options;
using Marten;
using Microsoft.Extensions.Options;
using OpenTelemetry.Trace;

namespace Crawlstone.Engine.Activity;

public static class ActivityConfiguration
{
    /// <summary>
    /// Adds the request log; an endpoint takes part with <see cref="RecordedRequestAttribute"/>.
    /// </summary>
    public static IServiceCollection AddActivity(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddSingleton<RequestLog>();
        services.AddSingleton<RequestQueue>();
        services.AddHostedService<RequestLogWriter>();
        services.AddSingleton<IRequestLogReader, RequestLogReader>();
        services.AddSingleton<IActivityReader, ActivityReader>();
        services.AddSingleton<IKeyActivityReader, ActivityReader>();
        services.AddSingleton<IKeyUsageReader, KeyUsageReader>();
        services.AddDemoData<ActivityDemoData>();
        services.AddTransient<IStartupFilter, RequestRecording>();
        services.ConfigureMarten(options => options.IndexRequests());
        services.AddRetention<RequestRecord>(record => record.At, RetentionOf);
        services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddProcessor(new FileTokenRedaction()));

        return services;
    }

    private static TimeSpan? RetentionOf(IServiceProvider services)
    {
        var options = services.GetRequiredService<IOptionsMonitor<RetentionOptions>>();

        return TimeSpan.FromDays(options.CurrentValue.RequestLogDays);
    }
}
