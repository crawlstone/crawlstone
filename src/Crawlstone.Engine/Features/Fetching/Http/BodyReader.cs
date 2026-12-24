using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Fetching.Http;

/// <summary>Reads a decompressed body, counting as it goes, so no compressed bomb gets past its limit.</summary>
internal sealed class BodyReader(NetworkClock clock)
{
    public static readonly TimeSpan IdleLimit = TimeSpan.FromSeconds(15);

    private const int BufferSize = 64 * 1024;

    public async Task<byte[]> ReadAsync(Stream stream, BodyLimit limit, CancellationToken cancellationToken)
    {
        using var body = new MemoryStream();

        // Never pooled: a read that outlives the idle limit still writes to it
        var buffer = new byte[BufferSize];

        while (await ReadPartAsync(stream, buffer, cancellationToken) is > 0 and var count)
        {
            var room = limit.Bytes - body.Length;
            if (count > room && !limit.CutsOff) throw TooLarge(limit);

            body.Write(buffer, 0, (int)Math.Min(count, room));
            if (count > room) break;
        }

        return body.ToArray();
    }

    public static CrawlstoneException TooLarge(BodyLimit limit) =>
        new(new CrawlstoneError(ErrorCode.TooLarge, $"The page is larger than {limit.Bytes / (1024 * 1024)} MB"));

    private async Task<int> ReadPartAsync(Stream stream, byte[] buffer, CancellationToken cancellationToken)
    {
        var read = stream.ReadAsync(buffer, cancellationToken);
        if (read.IsCompleted) return await read;

        try
        {
            return await read.AsTask().WaitAsync(IdleLimit, clock.Provider, cancellationToken);
        }
        catch (TimeoutException exception)
        {
            var message = $"The site sent nothing for {IdleLimit.TotalSeconds:0} seconds in the middle of the page";
            throw new CrawlstoneException(new CrawlstoneError(ErrorCode.Timeout, message), exception);
        }
    }
}
