using Crawlstone.Engine.Content.Options;

namespace Crawlstone.Engine.Content.Requests;

/// <summary>
/// What to make of a fetched body.
/// </summary>
/// <param name="Options">What of the page is kept.</param>
/// <param name="Needs">Which parts of the page are wanted.</param>
public sealed record ContentRequest(ContentOptions Options, ContentNeeds Needs);
