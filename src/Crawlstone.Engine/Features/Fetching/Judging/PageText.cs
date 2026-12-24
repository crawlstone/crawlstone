using System.Text;

namespace Crawlstone.Engine.Features.Fetching.Judging;

/// <summary>A body as text, good enough to look for markup in. What the page says is decoded elsewhere.</summary>
internal static class PageText
{
    // A challenge, a shell and a refresh are small, so the rest of a huge page changes nothing
    private const int LongestRead = 5 * 1024 * 1024;

    public static string Decode(byte[] body, Encoding? declared)
    {
        var length = Math.Min(body.Length, LongestRead);
        using var stream = new MemoryStream(body, 0, length);
        using var reader = new StreamReader(stream, declared ?? Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

        return reader.ReadToEnd();
    }
}
