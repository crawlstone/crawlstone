using System.Security.Cryptography;

namespace Crawlstone.Engine.Features.Extraction.Prompts;

/// <summary>
/// Puts a page between marks it can't know, so it can't pretend to end early and go on as an instruction.
/// </summary>
internal static class PageFrame
{
    private const int MarkBytes = 8;

    public static string Around(PageText page, string markdown)
    {
        // A query can hold a token, and a user name a password; neither is of use to a model
        var address = page.Url.GetComponents(UriComponents.SchemeAndServer | UriComponents.Path, UriFormat.UriEscaped);
        var content = $"URL: {address}\nTitle: {page.Title}\n\n{markdown}";
        var mark = MarkOutside(content);

        return $"The page is everything between the two marks {mark}.\n{mark}\n{content}\n{mark}";
    }

    private static string MarkOutside(string content)
    {
        while (true)
        {
            var mark = $"page-{RandomNumberGenerator.GetHexString(MarkBytes * 2, lowercase: true)}";
            if (!content.Contains(mark, StringComparison.OrdinalIgnoreCase)) return mark;
        }
    }
}
