using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Content.Documents;

// What the process that reads a document writes back: the document, or why there is none
public sealed record DocumentAnswer(ParsedDocument? Document, CrawlstoneError? Error);
