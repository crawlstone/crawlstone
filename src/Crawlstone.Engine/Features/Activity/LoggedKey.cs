namespace Crawlstone.Engine.Features.Activity;

/// <summary>
/// An API key the request log can be filtered by.
/// </summary>
/// <param name="Id">The id of the key.</param>
/// <param name="Name">The name of the key.</param>
public sealed record LoggedKey(Guid Id, string Name);
