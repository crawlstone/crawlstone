using System.Text;
using Flint.Infrastructure.Errors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;
using Wolverine.Http;

namespace Flint.Infrastructure.Blobs;

public static class GetFileEndpoint
{
    public const string Route = "/files/{token}";

    private const string Binary = "application/octet-stream";

    // The rest goes to a temporary file
    private const int MostInMemory = 256 * 1024;

    // The only types a browser may show in place: a page or an SVG shown from here would run as Flint
    private static readonly HashSet<string> Inline =
        new(["image/png", "image/jpeg", "image/gif", "image/webp", "image/avif"], StringComparer.OrdinalIgnoreCase);

    public static string PathOf(string token) => $"/files/{token}";

    // Anonymous, since clients hand these links on and the token is the secret
    [AllowAnonymous]
    [WolverineGet(Route)]
    public static async Task<IResult> Get(
        string token, IBlobStore blobs, HttpContext context, CancellationToken cancellationToken)
    {
        var blob = await blobs.OpenAsync(token, cancellationToken) ?? throw NotFound();
        var contentType = ContentTypeOf(blob);
        SetHeaders(context.Response, contentType, blob.Size);

        return Results.Stream(body => SendAsync(blob, body, context.RequestAborted), contentType.ToString());
    }

    private static FlintException NotFound() =>
        new(new FlintError(ErrorCode.NotFound, "This file doesn't exist or has expired."));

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

    private static async Task SendAsync(Blob blob, Stream body, CancellationToken cancellationToken)
    {
        await using var spool = new FileBufferingWriteStream(MostInMemory);

        // A slow client would keep the blob's connection for hours, and the database has few of them
        await using (blob)
        {
            await blob.Content.CopyToAsync(spool, cancellationToken);
        }

        await spool.DrainBufferAsync(body, cancellationToken);
    }
}
