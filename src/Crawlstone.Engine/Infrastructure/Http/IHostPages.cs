namespace Crawlstone.Engine.Infrastructure.Http;

/// <summary>
/// What a host with pages beside the API adds to the pipeline, each part where it has to stand. Without one in the
/// services every path is answered as an API.
/// </summary>
public interface IHostPages
{
    /// <summary>Ahead of the routing, for the requests <see cref="PageRequests"/> takes for a page.</summary>
    void UseErrors(IApplicationBuilder pages);

    /// <summary>Behind the authorization and the limits, ahead of the drain of the API.</summary>
    void UseAntiforgery(IApplicationBuilder app);

    /// <summary>Behind the drain of the API, ahead of every endpoint.</summary>
    void UseDrain(IApplicationBuilder app);
}
