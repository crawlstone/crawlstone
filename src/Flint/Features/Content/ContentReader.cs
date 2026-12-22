using Flint.Features.Content.Decoding;
using Flint.Features.Content.Markdown;
using Flint.Features.Fetching;
using Flint.Infrastructure.Errors;
using Microsoft.Extensions.Options;

namespace Flint.Features.Content;

public sealed class ContentReader(
    IOptionsMonitor<ContentLimitsOptions> limits, TimeProvider time, ILogger<ContentReader> logger)
    : IContentReader, IDisposable
{
    public const int MaxBodyBytes = 20 * 1024 * 1024;

    public static readonly TimeSpan PageTimeLimit = TimeSpan.FromSeconds(30);

    private readonly ReadingPlaces _places = new(limits, time, logger);

    public async Task<PageContent> ReadAsync(
        FetchedPage page, ContentOptions options, ContentNeeds needs, CancellationToken cancellationToken)
    {
        if (page.Body.Length > MaxBodyBytes) throw Failed(ErrorCode.TooLarge, "The page is larger than 20 MB.");

        var request = new ContentRequest(options, needs);
        return await _places.RunAsync(ReadPageAsync, PageTimeLimit, cancellationToken);

        Task<PageContent> ReadPageAsync(CancellationToken token) =>
            Task.FromResult(Read(page, request, new PageBudget(token)));
    }

    private PageContent Read(FetchedPage page, ContentRequest request, PageBudget budget)
    {
        var kind = ContentSniffer.KindOf(page);
        if (kind is DocumentKind.Pdf or DocumentKind.Docx or DocumentKind.Unsupported) throw Unreadable(page);

        var text = TextDecoder.Decode(page);
        var content = kind == DocumentKind.Html
            ? HtmlContent.Read(page, text, request, budget)
            : ReadText(kind, text, request.Needs, budget);

        return Limited(content, budget);
    }

    private static PageContent ReadText(DocumentKind kind, string text, ContentNeeds needs, PageBudget budget) =>
        new(
            Markdown: needs.HasFlag(ContentNeeds.Markdown) ? TextContent.MarkdownOf(kind, text) : null,
            Html: needs.HasFlag(ContentNeeds.Html) ? HtmlOf(text, budget) : null,
            RawHtml: needs.HasFlag(ContentNeeds.RawHtml) ? text : null,
            Links: [],
            Images: [],
            Metadata: new PageMetadata(),
            DiscoveredLinks: [],
            Warnings: []);

    private static string? HtmlOf(string text, PageBudget budget) =>
        budget.Written("HTML", writer => TextContent.WriteHtml(text, writer));

    private PageContent Limited(PageContent content, PageBudget budget)
    {
        var megabytes = limits.CurrentValue.MaxMarkdownMegabytes;
        var markdown = content.Markdown is { } written ? MarkdownText.Cut(written, megabytes * 1024 * 1024) : null;
        if (markdown?.Length != content.Markdown?.Length) budget.Warn($"The Markdown was cut at {megabytes} MB.");

        return content with
        {
            Markdown = markdown,
            Warnings = budget.Warnings
        };
    }

    private static FlintException Unreadable(FetchedPage page) =>
        Failed(ErrorCode.Unprocessable, $"Flint can't read content of type '{page.ContentType ?? "unknown"}'.");

    private static FlintException Failed(ErrorCode code, string message) => new(new FlintError(code, message));

    public void Dispose() => _places.Dispose();
}
