using System.Collections.Concurrent;

namespace Crawlstone.Engine.Tests.Features.Activity.Support;

// Tells a test that the call it named has arrived, which then waits for good
public static class WaitingCalls
{
    private static readonly ConcurrentDictionary<string, TaskCompletionSource<Guid>> Calls = new();

    public static TaskCompletionSource<Guid> Of(string name) =>
        Calls.GetOrAdd(name, _ => new(TaskCreationOptions.RunContinuationsAsynchronously));

    public static Task Never { get; } = new TaskCompletionSource().Task;
}
