namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>An action came to nothing; `what` goes on from its name, such as "threw an error".</summary>
internal sealed class ActionFailedException(string what) : Exception(what);
