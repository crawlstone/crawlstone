using Flint.Features.Content;
using Flint.Features.Content.Documents;
using Flint.Tests.Features.Content.Support;

namespace Flint.Tests.Features.Content.Documents.Support;

public static class ParsedDocumentExtensions
{
    extension(ParsedDocument document)
    {
        public PageContent ToContent() =>
            DocumentContent.Read(
                ContentSources.Of([]),
                document,
                new ContentRequest(new ContentOptions(), ContentSources.CleanedParts),
                new PageBudget(CancellationToken.None));

        public string Markdown => document.ToContent().Markdown!;
    }
}
