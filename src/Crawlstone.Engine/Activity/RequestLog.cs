using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Infrastructure.Critterstack.Persistence;
using Crawlstone.Engine.Infrastructure.Http;
using Crawlstone.Engine.Infrastructure.Security.Authentication;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Microsoft.AspNetCore.Diagnostics;

namespace Crawlstone.Engine.Activity;

/// <summary>
/// Records what callers ask for: one record per API call, playground run and job page.
/// </summary>
public sealed class RequestLog(RequestQueue queue, IHttpContextAccessor http, Ids ids, TimeProvider time)
{
    /// <summary>
    /// Runs the work and records it as a request of this kind, however it ends.
    /// Within a recorded API call of this kind the call's record covers it; work of other kinds there gets none.
    /// </summary>
    public async Task<T> RecordAsync<T>(RequestKind kind, Caller caller, Func<RequestEntry, Task<T>> work)
    {
        var call = caller.Kind is CallerKind.Job
            ? null
            : http.HttpContext;

        var called = call is null
            ? null
            : KindOf(call);

        var entry = EntryOf(kind, called, call?.Features.Get<RequestEntry>());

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

    /// <summary>
    /// Runs an API call and records it when its endpoint asks for that and its key is valid.
    /// </summary>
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

    private RequestEntry EntryOf(RequestKind kind, RequestKind? called, RequestEntry? outer)
    {
        if (called is null || outer is null) return NewEntry(ids.New());
        if (called == kind) return outer;

        // No record of its own, so the call's has to tell what it moved
        return new RequestEntry(ids.New(), time.GetUtcNow())
        {
            Traffic = outer.Traffic
        };
    }

    private RequestEntry NewEntry(Guid id) => new(id, time.GetUtcNow());

    // The exception handling takes the endpoint off the request and remembers it here
    private static RequestKind? KindOf(HttpContext context)
    {
        var endpoint = context.Features.Get<IExceptionHandlerFeature>()?.Endpoint ?? context.GetEndpoint();

        return endpoint?.Metadata.GetMetadata<RecordedRequestAttribute>()?.Kind;
    }
}
