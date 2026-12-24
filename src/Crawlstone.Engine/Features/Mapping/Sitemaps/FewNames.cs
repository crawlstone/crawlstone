using System.Xml;

namespace Crawlstone.Engine.Features.Mapping.Sitemaps;

/// <summary>The names in one file. A reader keeps each of them, so a file with too many is broken off.</summary>
internal sealed class FewNames : NameTable
{
    // A sitemap has a dozen names, a feed with whole pages in it some hundred
    private const int MostCharacters = 20_000;

    private int _characters;

    public override string Add(char[] key, int start, int len)
    {
        if (Get(key, start, len) is { } known) return known;

        Count(len);

        return base.Add(key, start, len);
    }

    // Namespaces come this way
    public override string Add(string key)
    {
        if (Get(key) is { } known) return known;

        Count(key.Length);

        return base.Add(key);
    }

    private void Count(int characters)
    {
        _characters += characters;
        if (_characters > MostCharacters) throw new XmlException("The file has too many names.");
    }
}
