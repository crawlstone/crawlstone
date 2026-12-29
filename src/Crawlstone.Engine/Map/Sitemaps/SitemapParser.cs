using System.IO.Compression;
using System.Text;
using System.Xml;

namespace Crawlstone.Engine.Map.Sitemaps;

// A few packed kilobytes can hold millions of names, so every read is bounded and a broken file counts up to the break
internal sealed class SitemapParser(Uri address)
{
    // Twice what the protocol allows
    private const int MostEntries = 100_000;

    private const int MostCharacters = 50_000_000;

    private const int MostTextCharacters = 5_000_000;

    private const int Preview = 1_024;

    // No address is longer
    private const int LongestText = 10_000;

    // A feed with whole pages in it goes deeper than a sitemap
    private const int Deepest = 64;

    // Of all addresses together: a short one that is relative to a long one is as long as both
    private const int MostUrlCharacters = 25_000_000;

    private readonly List<ListedPage> _pages = [];

    private readonly List<Uri> _files = [];

    private readonly char[] _part = new char[LongestText];

    private long _urlCharacters;

    // Of the entry that is being read: its date may stand before its address or after it
    private DateTimeOffset? _date;

    private bool _hasPage;

    private bool IsFull => _pages.Count + _files.Count >= MostEntries || _urlCharacters >= MostUrlCharacters;

    // `address` is that of the file, which the ones it lists can be relative to
    public static SitemapFile Parse(byte[] body, Uri address) => new SitemapParser(address).Parse(body);

    private SitemapFile Parse(byte[] body)
    {
        try
        {
            using var content = Open(body);
            var start = StartOfXml(body);
            var isWhole = start < 0
                ? ReadText(content)
                : ReadXml(content, start);

            return new SitemapFile(_pages, _files, isWhole);
        }
        catch (Exception exception) when (exception is XmlException or InvalidDataException)
        {
            // What came before the broken place is good
            return new SitemapFile(_pages, _files, IsWhole: false);
        }
    }

    private static Stream Open(byte[] body)
    {
        var stream = new MemoryStream(body, writable: false);

        return body is [0x1F, 0x8B, ..]
            ? new GZipStream(stream, CompressionMode.Decompress)
            : stream;
    }

    // Past blank lines, which XML allows nowhere before its declaration; -1 for a text
    private static int StartOfXml(byte[] body)
    {
        using var content = Open(body);
        var preview = new byte[Preview];
        var length = content.ReadAtLeast(preview, Preview, throwOnEndOfStream: false);
        var start = preview.AsSpan(0, length).IndexOf((byte)'<');
        if (start < 0) return -1;

        var before = Encoding.UTF8.GetString(preview, 0, start).Trim('\uFEFF', '\uFFFD', ' ', '\t', '\r', '\n', '\0');
        var hasBom = preview is [0xFF, 0xFE, ..] or [0xFE, 0xFF, ..];

        return before.Length > 0
            ? -1
            : hasBom ? 0 : start;
    }

    private bool ReadXml(Stream content, int start)
    {
        content.ReadExactly(new byte[start]);
        using var limited = new NodeLimitStream(content);
        using var reader = XmlReader.Create(limited, CreateSettings());

        // The names of the elements around the reader, the outermost first, and the text of the innermost
        var names = new List<string>();
        var text = new StringBuilder();

        while (!IsFull && reader.Read() && reader.Depth < Deepest)
        {
            limited.StartNode();

            switch (reader.NodeType)
            {
                case XmlNodeType.Element:
                    text.Clear();
                    names.RemoveRange(reader.Depth, names.Count - reader.Depth);
                    names.Add(reader.LocalName);
                    if (names is [.., "url" or "item" or "entry"]) StartEntry();
                    if (IsLinkOfEntry()) AddPage(reader.GetAttribute("href"));
                    break;

                case XmlNodeType.Text or XmlNodeType.CDATA when text.Length < LongestText:
                    text.Append(_part, 0, reader.ReadValueChunk(_part, 0, LongestText - text.Length));
                    break;

                // Only here, since the text of a file that is cut off may be half an address
                case XmlNodeType.EndElement:
                    names.RemoveRange(reader.Depth + 1, names.Count - reader.Depth - 1);
                    if (names is [.., "url", "loc"] or [.., "item", "link"]) AddPage(text.ToString());
                    if (names is [.., "sitemap", "loc"]) AddFile(text.ToString());
                    if (names is [.., "url", "lastmod"] or [.., "item", "pubDate"] or [.., "entry", "updated"])
                        AddDate(text.ToString());
                    text.Clear();
                    break;
            }
        }

        return reader.EOF;

        bool IsLinkOfEntry() =>
            names is [.., "entry", "link"] && reader.GetAttribute("rel") is null or "alternate";
    }

    private static XmlReaderSettings CreateSettings() =>
        new()
        {
            XmlResolver = null,
            IgnoreComments = true,
            IgnoreWhitespace = true,
            NameTable = new FewNames(),
            IgnoreProcessingInstructions = true,
            DtdProcessing = DtdProcessing.Prohibit,
            MaxCharactersInDocument = MostCharacters
        };

    private bool ReadText(Stream content)
    {
        using var reader = new StreamReader(content, Encoding.UTF8);
        var text = new char[MostTextCharacters];
        var read = text.AsSpan(0, reader.ReadBlock(text));
        var isWhole = reader.Peek() < 0;

        // The last line of a file that is cut off may be half an address
        if (!isWhole) read = read[..(read.LastIndexOfAny('\r', '\n') + 1)];

        foreach (var line in read.EnumerateLines())
        {
            if (IsFull) return false;

            // Anything else is no list of addresses, but some page the site answers with
            if (line.TrimStart().StartsWith("http")) AddPage(line.ToString());
        }

        return isWhole;
    }

    private void StartEntry()
    {
        _date = null;
        _hasPage = false;
    }

    private void AddPage(string? text)
    {
        if (Resolve(text) is not { } url) return;

        _pages.Add(new ListedPage(url, _date));
        _hasPage = true;
    }

    private void AddFile(string text)
    {
        if (Resolve(text) is { } url) _files.Add(url);
    }

    private void AddDate(string text)
    {
        _date = SitemapDates.Read(text);
        if (!_hasPage) return;

        _pages[^1] = _pages[^1] with
        {
            LastModified = _date
        };
    }

    private Uri? Resolve(string? text)
    {
        // Relative to the file, nothing is the file itself
        var isAddress = !string.IsNullOrWhiteSpace(text);
        if (!isAddress || !Uri.TryCreate(address, text!.Trim(), out var url)) return null;

        _urlCharacters += url.AbsoluteUri.Length;
        return url;
    }
}
