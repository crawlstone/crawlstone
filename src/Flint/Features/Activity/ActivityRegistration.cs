using Flint.Features.Activity.Demo;
using Flint.Features.Settings;
using Flint.Infrastructure.DemoData;
using Flint.Infrastructure.Retention;
using Marten;
using Microsoft.Extensions.Options;
using OpenTelemetry.Trace;

namespace Flint.Features.Activity;

public static class ActivityRegistration
{
    extension(IServiceCollection services)
    {
        // The request log; an endpoint takes part with [RecordedRequest]
        public IServiceCollection AddActivity()
        {
            services.AddHttpContextAccessor();
            services.AddSingleton<RequestLog>();
            services.AddSingleton<RequestQueue>();
            services.AddHostedService<RequestLogWriter>();
            services.AddSingleton<IRequestLogReader, RequestLogReader>();
            services.AddSingleton<IActivityReader, ActivityReader>();
            services.AddDemoData<ActivityDemoData>();
            services.AddTransient<IStartupFilter, RequestRecording>();
            services.ConfigureMarten(options => options.IndexRequests());
            services.AddRetention<RequestRecord>(record => record.At, RetentionOf);
            services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddProcessor(new FileTokenRedaction()));

            return services;
        }
    }

    private static TimeSpan? RetentionOf(IServiceProvider services)
    {
        var options = services.GetRequiredService<IOptionsMonitor<RetentionOptions>>();

        return TimeSpan.FromDays(options.CurrentValue.RequestLogDays);
    }
}
