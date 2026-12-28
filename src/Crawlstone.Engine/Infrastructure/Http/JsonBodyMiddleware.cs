using System.Globalization;
using System.Text.Json;
using Crawlstone.Engine.Infrastructure.Errors;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Infrastructure.Http;

// Wolverine would answer without a reason and log the caller's typo as an error of Crawlstone's
/// <summary>
/// Refuses a JSON body that its endpoint can't take, and says why.
/// </summary>
public sealed class JsonBodyMiddleware(RequestDelegate next, IOptions<JsonOptions> json)
{
    private const string ContentType = "application/json";

    private JsonSerializerOptions Options => json.Value.SerializerOptions;

    public async Task InvokeAsync(HttpContext context)
    {
        if (FindRequestType(context) is not { } type)
        {
            await next(context);
            return;
        }

        var request = context.Request;
        var sent = request.Body;
        using var body = new MemoryStream();
        await sent.CopyToAsync(body, context.RequestAborted);
        await EnsureReadableAsync(body, type, context.RequestAborted);

        body.Position = 0;
        request.Body = body;

        try
        {
            await next(context);
        }
        finally
        {
            request.Body = sent;
        }
    }

    private static Type? FindRequestType(HttpContext context)
    {
        var accepts = context.GetEndpoint()?.Metadata.GetMetadata<IAcceptsMetadata>();

        return accepts?.ContentTypes.Contains(ContentType) is true
            ? accepts.RequestType
            : null;
    }

    private async Task EnsureReadableAsync(MemoryStream body, Type type, CancellationToken cancellationToken)
    {
        if (body.Length == 0) throw Refusal("The request body is empty. Send a JSON object.");

        try
        {
            body.Position = 0;
            await JsonSerializer.DeserializeAsync(body, type, Options, cancellationToken);
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            throw await ExplainAsync(body, type, exception, cancellationToken);
        }
    }

    // The exception's own words name Crawlstone's types and may quote what was sent
    private async Task<CrawlstoneException> ExplainAsync(
        MemoryStream body, Type type, Exception cause, CancellationToken cancellationToken)
    {
        try
        {
            body.Position = 0;
            using var document = await JsonDocument.ParseAsync(body, default, cancellationToken);
            var mistakes = BodyMistakes.Find(document.RootElement, type, Options);

            return document.RootElement.ValueKind is JsonValueKind.Object
                ? Refusal(mistakes, cause)
                : Refusal("The request body must be a JSON object.", cause);
        }
        catch (JsonException exception)
        {
            return Refusal($"The request body is not valid JSON{PlaceOf(exception)}.", cause);
        }
        catch (InvalidOperationException)
        {
            return Refusal("The request body holds characters that are no valid Unicode.", cause);
        }
    }

    private static string PlaceOf(JsonException exception) =>
        exception is { LineNumber: { } line, BytePositionInLine: { } position }
            ? string.Create(CultureInfo.InvariantCulture, $": line {line + 1}, position {position + 1}")
            : "";

    private static CrawlstoneException Refusal(IReadOnlyDictionary<string, string[]> mistakes, Exception cause)
    {
        if (mistakes.Count == 0) return Refusal("The request body does not fit this request.", cause);

        var error = new CrawlstoneError(ErrorCode.InvalidRequest, mistakes.Values.First()[0])
        {
            Details = mistakes
        };

        return new CrawlstoneException(error, cause);
    }

    private static CrawlstoneException Refusal(string message, Exception? cause = null) =>
        new(new CrawlstoneError(ErrorCode.InvalidRequest, message), cause);
}
