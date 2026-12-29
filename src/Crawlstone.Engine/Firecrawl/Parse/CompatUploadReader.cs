using Crawlstone.Engine.Content.Pipeline;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Scrape.Requests;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Firecrawl.Parse;

// Reads the form by hand, so a mistake in it is told in Firecrawl's shape. A large file waits on the disk
internal sealed class CompatUploadReader(
    IOptionsMonitor<FetchingOptions> fetching, UploadRoom room, TimeProvider time)
{
    private const string FileField = "file";

    private const string OptionsField = "options";

    private const int Megabyte = 1024 * 1024;

    private const int MaxOptionsLength = 1_000_000;

    private const int MaxFields = 20;

    private const int MaxNameLength = 255;

    // The request's own timeout is in the form, and a slow sender may hold a file open only so long
    private static readonly TimeSpan TimeLimit = TimeSpan.FromMinutes(5);

    // A larger one would arrive whole, only to be refused by the reader
    private int MaxMegabytes =>
        Math.Min(fetching.CurrentValue.MaxBodyMegabytes, ContentReader.MaxDocumentBytes / Megabyte);

    private long MaxBodyBytes => ((long)MaxMegabytes + 1) * Megabyte;

    public async Task<CompatUpload> ReadAsync(
        HttpRequest request, Caller caller, CancellationToken cancellationToken)
    {
        if (!request.HasFormContentType) throw CompatRefusals.Of("The request must be multipart/form-data.");

        LimitBody(request);
        TakeRoom(request, caller);
        var form = await ReadFormAsync(request, cancellationToken);
        var file = FileOf(form);
        var options = await OptionsOf(form, cancellationToken);

        var name = NameOf(file.FileName);
        var upload = new UploadedFile(name, CompatFileTypes.ContentTypeOf(name, file.ContentType), file.OpenReadStream)
        {
            IsPrivate = options.ZeroDataRetention is true
        };

        return new CompatUpload(upload, options);
    }

    // By hand instead of an attribute, since the limit is a setting
    private void LimitBody(HttpRequest request)
    {
        var limit = request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();

        if (limit is { IsReadOnly: false }) limit.MaxRequestBodySize = MaxBodyBytes;
    }

    // Until the answer is out, as long as the form keeps its files
    private void TakeRoom(HttpRequest request, Caller caller)
    {
        var bytes = Math.Min(request.ContentLength ?? MaxBodyBytes, MaxBodyBytes);

        request.HttpContext.Response.RegisterForDispose(room.Take(caller, bytes));
    }

    private async Task<IFormCollection> ReadFormAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        var limits = new FormOptions
        {
            ValueCountLimit = MaxFields,
            ValueLengthLimit = MaxOptionsLength,
            // The body as a whole is limited already, with an answer that says so
            MultipartBodyLengthLimit = long.MaxValue
        };

        using var timer = new CancellationTokenSource(TimeLimit, time);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(timer.Token, cancellationToken);

        try
        {
            return await request.ReadFormAsync(limits, either.Token);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            var error = new CrawlstoneError(
                ErrorCode.Timeout, $"The file did not arrive within {TimeLimit.TotalMinutes:0} minutes.");
            throw new CrawlstoneException(error, exception);
        }
        catch (Exception exception) when (exception is InvalidDataException || IsCutOff(exception))
        {
            throw CompatRefusals.Of("Invalid multipart form-data request.", exception);
        }
    }

    // A form that ends too early is a bare IOException, unlike a full disk
    private static bool IsCutOff(Exception exception) =>
        exception.GetType() == typeof(IOException) && exception.HResult == new IOException().HResult;

    private IFormFile FileOf(IFormCollection form)
    {
        if (form.Files.GetFiles(FileField) is not [var file])
            throw CompatRefusals.Of(FileField, $"The form needs one `{FileField}`, sent with a file name.");

        if (file.Length == 0) throw CompatRefusals.Of(FileField, "The file is empty.");

        return file.Length <= (long)MaxMegabytes * Megabyte
            ? file
            : throw new CrawlstoneException(new CrawlstoneError(
                ErrorCode.TooLarge, $"The file is larger than {MaxMegabytes} MB."));
    }

    private static async Task<CompatScrapeOptions> OptionsOf(IFormCollection form, CancellationToken cancellationToken)
    {
        var sent = form[OptionsField];
        if (sent.Count > 1) throw CompatRefusals.Of(OptionsField, $"The form can have only one `{OptionsField}`.");

        return string.IsNullOrWhiteSpace(sent)
            ? new CompatScrapeOptions()
            : await CompatJson.ReadFieldAsync<CompatScrapeOptions>(OptionsField, sent.ToString(), cancellationToken);
    }

    // Only told and logged, never a path here
    private static string NameOf(string sent)
    {
        var last = sent[(sent.LastIndexOfAny(['/', '\\']) + 1)..];
        var name = string
            .Concat(last.Where(character => !char.IsControl(character)))
            .Trim();
        if (name.Length == 0) return "upload";

        // Its end says what it is; the cut may not leave half of a pair
        var start = Math.Max(0, name.Length - MaxNameLength);
        if (char.IsLowSurrogate(name[start])) start++;

        return name[start..];
    }
}
