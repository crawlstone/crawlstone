namespace Crawlstone.Engine.Features.Jobs.Requests;

/// <summary>
/// An address of a batch that cannot be scraped.
/// </summary>
/// <param name="Index">The position in the request, from 0.</param>
/// <param name="Text">The address as sent.</param>
/// <param name="Problem">Why it cannot be scraped.</param>
public sealed record InvalidUrl(int Index, string Text, string Problem);
