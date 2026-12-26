namespace Crawlstone.Engine.Features.Content.Dom;

/// <summary>
/// One image of a <c>srcset</c>.
/// </summary>
/// <param name="Url">Address of the image.</param>
/// <param name="Descriptor">Its size such as <c>800w</c> or <c>2x</c>, empty when none is given.</param>
public sealed record SourceCandidate(string Url, string Descriptor);
