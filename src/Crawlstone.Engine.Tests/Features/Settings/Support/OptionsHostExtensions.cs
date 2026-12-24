using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Tests.Features.Settings.Support;

public static class OptionsHostExtensions
{
    extension(IAlbaHost host)
    {
        public T Options<T>() => host.Services.GetRequiredService<IOptionsMonitor<T>>().CurrentValue;

        // Waits on the monitor's own change event, as a consumer that caches does
        public async Task WaitForOptionsAsync<T>(Func<T, bool> predicate, CancellationToken cancellationToken)
        {
            var monitor = host.Services.GetRequiredService<IOptionsMonitor<T>>();
            var reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var listening = monitor.OnChange(Check);

            Check(monitor.CurrentValue);
            await reached.Task.WaitAsync(Timeouts.Projection, TimeProvider.System, cancellationToken);

            void Check(T options)
            {
                if (predicate(options)) reached.TrySetResult();
            }
        }
    }
}
