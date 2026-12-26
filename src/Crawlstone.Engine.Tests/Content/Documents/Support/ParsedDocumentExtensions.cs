using System.Net;
using System.Text.RegularExpressions;
using Crawlstone.Engine.Content.Documents;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Content.Pipeline;
using Crawlstone.Engine.Content.Requests;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Tests.Content.Support;

namespace Crawlstone.Engine.Tests.Content.Documents.Support;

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

        // The words of the HTML, each as often as it stands there
        public IReadOnlyList<string> Words =>
            WebUtility
                .HtmlDecode(Markup().Replace(document.Html, " "))
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
    }

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex Markup();
}
