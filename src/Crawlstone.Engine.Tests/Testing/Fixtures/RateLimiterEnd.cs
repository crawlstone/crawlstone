using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Tests.Testing.Fixtures;

/// <summary>
/// Ends the timer of ASP.NET's rate limiting with its host. The framework never does, and the timer holds the pipeline
/// and with it the host: nothing for the one host of a process, gigabytes for the hundreds of a test run.
/// </summary>
public sealed class RateLimiterEnd : IStartupFilter, IDisposable
{
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private RequestDelegate? _pipeline;

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
        app =>
        {
            app.Use(Remember);
            next(app);
        };

    private RequestDelegate Remember(RequestDelegate pipeline)
    {
        _pipeline = pipeline;
        return pipeline;
    }

    public void Dispose()
    {
        if (_pipeline is null) return;

        var middleware = StepsOf(_pipeline).First(step => step.GetType().Name == "RateLimitingMiddleware");
        var limiter = middleware.GetType().GetField("_endpointLimiter", Fields)!.GetValue(middleware);
        ((IDisposable)limiter!).Dispose();
        _pipeline = null;
    }

    // Each middleware, or the closure of one, holds what comes after it
    private static IEnumerable<object> StepsOf(RequestDelegate pipeline)
    {
        var known = new HashSet<object>(ReferenceEqualityComparer.Instance);
        var waiting = new Queue<RequestDelegate>([pipeline]);

        while (waiting.TryDequeue(out var next))
        {
            if (next.Target is not { } step || !known.Add(step)) continue;

            yield return step;

            foreach (var follower in FollowersOf(step))
            {
                waiting.Enqueue(follower);
            }
        }
    }

    private static IEnumerable<RequestDelegate> FollowersOf(object step) =>
        TypesOf(step)
            .SelectMany(type => type.GetFields(Fields))
            .Select(field => field.GetValue(step))
            .OfType<RequestDelegate>();

    // A private field of a base type is found on that type alone
    private static IEnumerable<Type> TypesOf(object step)
    {
        for (var type = step.GetType(); type is not null; type = type.BaseType)
        {
            yield return type;
        }
    }
}
