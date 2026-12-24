using System.Net;
using System.Text.RegularExpressions;
using Crawlstone.Engine.Features.Content;
using Crawlstone.Engine.Features.Content.Documents;
using Crawlstone.Engine.Tests.Features.Content.Support;

namespace Crawlstone.Engine.Tests.Features.Content.Documents.Support;

public static partial class ParsedDocumentExtensions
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

        /// <summary>The words of the HTML, each as often as it stands there.</summary>
        public IReadOnlyList<string> Words =>
            WebUtility
                .HtmlDecode(Markup().Replace(document.Html, " "))
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
    }

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex Markup();
}
