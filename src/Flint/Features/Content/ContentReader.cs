using Flint.Features.Content.Decoding;
using Flint.Features.Content.Markdown;
using Flint.Features.Fetching;
using Flint.Infrastructure.Errors;
using Microsoft.Extensions.Options;

namespace Flint.Features.Content;

public sealed class ContentReader(IOptionsMonitor<ContentLimitsOptions> limits, TimeProvider time) : IContentReader
{
    public const int MaxBodyBytes = 20 * 1024 * 1024;

    public static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(30);

    // Parsing is all computation: no more pages at once than there are cores, so requests are not starved
    private readonly TaskScheduler _scheduler =
        new ConcurrentExclusiveSchedulerPair(TaskScheduler.Default, Environment.ProcessorCount).ConcurrentScheduler;

    public async Task<PageContent> ReadAsync(
        FetchedPage page, ContentOptions options, ContentNeeds needs, CancellationToken cancellationToken)
    {
        if (page.Body.Length > MaxBodyBytes) throw Failed(ErrorCode.TooLarge, "The page is larger than 20 MB.");

        var request = new ContentRequest(options, needs);
        using var limit = new CancellationTokenSource(TimeLimit, time);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, limit.Token);

        try
        {
            return await Task.Factory.StartNew(
                () => Read(page, request, stop.Token),
                stop.Token,
                TaskCreationOptions.DenyChildAttach,
                _scheduler);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw Failed(ErrorCode.Timeout, "Reading the page took longer than 30 seconds.");
        }
    }

    private PageContent Read(FetchedPage page, ContentRequest request, CancellationToken cancellationToken)
    {
        var kind = ContentSniffer.KindOf(page);
        if (kind is DocumentKind.Pdf or DocumentKind.Docx or DocumentKind.Unsupported) throw Unreadable(page);

        var text = TextDecoder.Decode(page);
        var content = kind == DocumentKind.Html
            ? HtmlContent.Read(page, text, request, cancellationToken)
            : ReadText(kind, text, request.Needs);

        return Limited(content);
    }

    private static PageContent ReadText(DocumentKind kind, string text, ContentNeeds needs) =>
        new(
            Markdown: needs.HasFlag(ContentNeeds.Markdown) ? TextContent.MarkdownOf(kind, text) : null,
            Html: needs.HasFlag(ContentNeeds.Html) ? TextContent.HtmlOf(text) : null,
            RawHtml: needs.HasFlag(ContentNeeds.RawHtml) ? text : null,
            Links: [],
            Images: [],
            Metadata: new PageMetadata(),
            DiscoveredLinks: [],
            Warnings: []);

    private PageContent Limited(PageContent content)
    {
        if (content.Markdown is not { } markdown) return content;

        var megabytes = limits.CurrentValue.MaxMarkdownMegabytes;
        var cut = MarkdownText.Cut(markdown, megabytes * 1024 * 1024);
        if (cut.Length == markdown.Length) return content;

        return content with
        {
            Markdown = cut,
            Warnings = [.. content.Warnings, $"The Markdown was cut at {megabytes} MB."]
        };
    }

    private static FlintException Unreadable(FetchedPage page) =>
        Failed(ErrorCode.Unprocessable, $"Flint can't read content of type '{page.ContentType ?? "unknown"}'.");

    private static FlintException Failed(ErrorCode code, string message) => new(new FlintError(code, message));
}
