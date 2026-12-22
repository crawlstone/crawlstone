using Flint.Infrastructure.Errors;

namespace Flint.Features.Content.Documents;

// What the process that reads a document writes back: the document, or why there is none
public sealed record DocumentAnswer(ParsedDocument? Document, FlintError? Error);
