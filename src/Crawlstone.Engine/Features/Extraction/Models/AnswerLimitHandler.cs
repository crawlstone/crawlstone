namespace Crawlstone.Engine.Features.Extraction.Models;

// The library reads a body to its end, however long it is
internal sealed class AnswerLimitHandler : DelegatingHandler
{
    // The longest answer the settings allow is a tenth of it
    public const int MaxAnswerBytes = 16 * 1_024 * 1_024;

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);

        try
        {
            await response.Content.LoadIntoBufferAsync(MaxAnswerBytes, cancellationToken);

            return response;
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }
}
