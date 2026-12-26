using System.Text;

namespace Crawlstone.Engine.Features.Fetching.Judging;

// Good enough to look for markup in; the page's text is decoded elsewhere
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
