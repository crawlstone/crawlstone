namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>
/// An address of a site.
/// </summary>
/// <param name="Url">The address.</param>
/// <param name="Title">The title of the page, <c>null</c> when unknown.</param>
/// <param name="Description">The description of the page, <c>null</c> when unknown.</param>
public sealed record CompatMapLink(string Url, string? Title, string? Description);
