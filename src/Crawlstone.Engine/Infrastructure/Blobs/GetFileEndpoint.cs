using System.Text;
using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;
using Wolverine.Http;

namespace Crawlstone.Engine.Infrastructure.Blobs;

public static class GetFileEndpoint
{
    public const string Route = "/files/{token}";

    private const string Binary = "application/octet-stream";

    /// <summary>
    /// How long a download may take before it is cut off.
    /// </summary>
    public static readonly TimeSpan LongestDownload = TimeSpan.FromMinutes(10);

    // The rest goes to a temporary file
    private const int MostInMemory = 256 * 1024;

    // The only types a browser may show in place: a page or an SVG shown from here would run as Crawlstone
    private static readonly HashSet<string> Inline =
        new(["image/png", "image/jpeg", "image/gif", "image/webp", "image/avif"], StringComparer.OrdinalIgnoreCase);

    public static string PathOf(string token) => $"/files/{token}";

    // Anonymous, since clients hand these links on and the token is the secret
    [AllowAnonymous]
    [WolverineGet(Route)]
    public static async Task<IResult> Get(
        string token, IBlobStore blobs, HttpContext context, TimeProvider time,
        CancellationToken cancellationToken)
    {
        var blob = await blobs.OpenAsync(token, cancellationToken) ?? throw NotFound();
        var contentType = ContentTypeOf(blob);
        SetHeaders(context.Response, contentType, blob.Size);

        return Results.Stream(body => SendAsync(blob, body, context, time), contentType.ToString());
    }

    private static CrawlstoneException NotFound() =>
        new(new CrawlstoneError(ErrorCode.NotFound, "This file doesn't exist or has expired."));

    // The type came from a fetched page, so one that cannot be read is served as bytes
    private static MediaTypeHeaderValue ContentTypeOf(Blob blob) =>
        Ascii.IsValid(blob.ContentType) && MediaTypeHeaderValue.TryParse(blob.ContentType, out var parsed)
            ? parsed
            : new(Binary);

    private static void SetHeaders(HttpResponse response, MediaTypeHeaderValue contentType, long size)
    {
        var disposition = Inline.Contains(contentType.MediaType.ToString())
            ? "inline"
            : "attachment";

        response.ContentLength = size;
        response.Headers.ContentDisposition = disposition;
        response.Headers.CacheControl = "private";
        response.Headers.XContentTypeOptions = "nosniff";
        response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
    }

    private static async Task SendAsync(Blob blob, Stream body, HttpContext context, TimeProvider time)
    {
        await using var spool = new FileBufferingWriteStream(MostInMemory);

        // A slow client would keep the blob's connection for hours, and the database has few of them
        await using (blob)
        {
            await blob.Content.CopyToAsync(spool, context.RequestAborted);
        }

        using var limit = new CancellationTokenSource(LongestDownload, time);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(limit.Token, context.RequestAborted);

        try
        {
            await spool.DrainBufferAsync(body, either.Token);
        }
        catch (OperationCanceledException) when (limit.IsCancellationRequested)
        {
            // The status is long sent, so only a broken connection says that the file isn't whole
            context.Abort();
        }
    }
}
