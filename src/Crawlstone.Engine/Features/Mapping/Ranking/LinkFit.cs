namespace Crawlstone.Engine.Features.Mapping.Ranking;

// How well a link fits a search: the phrase in the title, then in the path, then its words
internal readonly record struct LinkFit(
    bool InTitle,
    bool InPath,
    int Words
) : IComparable<LinkFit>
{
    public int CompareTo(LinkFit other) =>
        (InTitle, InPath, Words).CompareTo((other.InTitle, other.InPath, other.Words));
}
