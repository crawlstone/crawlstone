using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Content.Documents;

/// <summary>
/// What the process that reads a document writes back.
/// </summary>
/// <param name="Document">The document, <c>null</c> when it could not be read.</param>
/// <param name="Error">Why there is no document, else <c>null</c>.</param>
public sealed record DocumentAnswer(ParsedDocument? Document, CrawlstoneError? Error);
