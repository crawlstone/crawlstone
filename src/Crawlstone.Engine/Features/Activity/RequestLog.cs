using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics;

namespace Crawlstone.Engine.Features.Activity;

/// <summary>Records what callers ask for: one record per API call, playground run and job page.</summary>
public sealed class RequestLog(RequestQueue queue, IHttpContextAccessor http, Ids ids, TimeProvider time)
{
    /// <summary>
    /// Runs the work with the entry that describes it. Within an API call of that kind it is the call's own entry, and
    /// within another one, the scrape of a search's hit for example, an entry nobody keeps. Everywhere else the entry
    /// is written when the work ends, however it ends.
    /// </summary>
    public async Task<T> RecordAsync<T>(RequestKind kind, Caller caller, Func<RequestEntry, Task<T>> work)
    {
        var call = caller.Kind is CallerKind.Job
            ? null
            : http.HttpContext;

        var called = call is null
            ? null
            : KindOf(call);

        var entry = called == kind && call?.Features.Get<RequestEntry>() is { } own
            ? own
            : NewEntry(ids.New());

        var start = time.GetTimestamp();

        try
        {
            return await work(entry);
        }
        catch (Exception exception)
        {
            entry.Fail(exception);
            throw;
        }
        finally
        {
            if (called is null) queue.Add(entry.ToRecord(kind, caller, time.GetElapsedTime(start)));
        }
    }

    /// <summary>Runs an API call and records it when its endpoint asks for that.</summary>
    public async Task RecordAsync(HttpContext context, RequestDelegate next)
    {
        var entry = NewEntry(context.RequestId);
        var start = time.GetTimestamp();
        context.Features.Set(entry);

        try
        {
            await next(context);
            entry.Answered(context.Response.StatusCode);
        }
        catch (Exception exception)
        {
            entry.Fail(exception);
            throw;
        }
        finally
        {
            // Without a valid key anyone could fill the log
            if (KindOf(context) is { } kind && context.User.Identity is { IsAuthenticated: true })
                queue.Add(entry.ToRecord(kind, context.User.Caller, time.GetElapsedTime(start)));
        }
    }

    private RequestEntry NewEntry(Guid id) => new(id, time.GetUtcNow());

    // The exception handling takes the endpoint off the request and remembers it here
    private static RequestKind? KindOf(HttpContext context)
    {
        var endpoint = context.Features.Get<IExceptionHandlerFeature>()?.Endpoint ?? context.GetEndpoint();

        return endpoint?.Metadata.GetMetadata<RecordedRequestAttribute>()?.Kind;
    }
}
