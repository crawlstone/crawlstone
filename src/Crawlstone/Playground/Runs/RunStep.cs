using Crawlstone.Engine.Features;

namespace Crawlstone.Playground.Runs;

/// <summary>
/// What a run is doing right now: a way of fetching, by the name of its rung, or the model's part.
/// </summary>
public enum RunStep
{
    Http,
    Browser,
    ProxyHttp,
    ProxyBrowser,
    Model
}
