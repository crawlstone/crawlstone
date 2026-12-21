using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Flint.Infrastructure.Errors;

namespace Flint.Features.Content.Dom;

// Parses without scripting or loading anything; AngleSharp itself keeps a DOM within 512 levels (HtmlDomTests)
public static class HtmlDom
{
    public const int MaxElements = 300_000;

    public static IHtmlDocument Parse(string html, CancellationToken cancellationToken)
    {
        var elements = 0;
        var options = new HtmlParserOptions
        {
            OnCreated = (_, _) => Count(++elements, cancellationToken)
        };

        return new HtmlParser(options).ParseDocument(html);
    }

    // The one checkpoint inside the parser, which no token reaches otherwise
    private static void Count(int elements, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (elements <= MaxElements) return;

        var error = new FlintError(ErrorCode.TooLarge, $"The page holds more than {MaxElements} elements.");
        throw new FlintException(error);
    }
}
