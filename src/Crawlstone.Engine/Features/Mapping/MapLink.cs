namespace Crawlstone.Engine.Features.Mapping;

/// <summary>
/// A page of a site as a map lists it.
/// </summary>
/// <param name="Url">Address of the page.</param>
/// <param name="Title">Title of the page, or the text of a link to it; <c>null</c> when neither is known.</param>
/// <param name="Description">Description of the page, <c>null</c> when unknown.</param>
/// <param name="LastModified">Date the sitemap gives for the page, <c>null</c> when it gives none.</param>
public sealed record MapLink(Uri Url, string? Title, string? Description, DateTimeOffset? LastModified);
