using Flint.Infrastructure.Errors;

namespace Flint.Features.Content;

// What reading one page may cost: too many nodes are refused, any other part past its limit is left out with a warning
public sealed class PageBudget(CancellationToken cancellationToken)
{
    // Elements, texts and comments of the page as it was sent; an element that costs more to read counts for several
    public const int MaxNodes = 600_000;

    public const int AttributesPerNode = 8;

    // Elements the parser opens again in each block since their tag was left open, and their attributes: an ordinary
    // page has none of them, and a page of 14 KB made half a million
    public const int MaxReopened = 100_000;

    // Characters AngleSharp goes through again, all of the page for each `<meta>`
    public const long MaxSearched = 20_000_000_000;

    // What tables and code in their cells add to make every row a full line
    public const int MaxAddedNodes = 500_000;

    public const int MaxAddress = 16_384;

    // Characters of all addresses once they are absolute, as many as the largest body has
    public const int MaxAddresses = 20_000_000;

    // Characters of one part of the answer
    public const int MaxWritten = 40_000_000;

    private readonly List<string> _warnings = [];

    private int _nodes;

    private int _reopened;

    private long _searched;

    private long _added;

    private long _addresses;

    public CancellationToken Token => cancellationToken;

    public IReadOnlyList<string> Warnings => _warnings;

    public void TakeNode(int weight = 1)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _nodes += weight;
        if (_nodes > MaxNodes) throw TooLarge($"The page holds more than {MaxNodes} elements, texts and comments.");
    }

    /// <summary>Few attributes come with their element, many count as nodes.</summary>
    public void TakeAttributes(int attributes) => TakeNode(attributes / AttributesPerNode);

    /// <summary>An element that is in the page once and that the parser opened again in a later block.</summary>
    public void TakeReopened(int attributes)
    {
        _reopened += 1 + attributes;
        if (_reopened > MaxReopened)
            throw TooLarge("The page leaves tags such as <b> or <font> open, and each later block repeats them.");
    }

    public void TakeSearch(int characters)
    {
        _searched += characters;
        if (_searched > MaxSearched) throw TooLarge("The page holds too many <meta> tags for its length.");
    }

    /// <summary>Whether a table may add this many nodes; the warning says what became of one that may not.</summary>
    public bool TryAddNodes(long nodes, string warning)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_added + nodes > MaxAddedNodes)
        {
            Warn(warning);
            return false;
        }

        _added += nodes;
        return true;
    }

    /// <summary>The address `resolve` makes of a reference, or null when it has none or it is past a limit.</summary>
    public string? Address(string reference, Func<string, Uri?> resolve)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var isWithin = reference.Length <= MaxAddress && _addresses < MaxAddresses;
        var address = isWithin ? resolve(reference)?.AbsoluteUri : null;
        if (isWithin && address is null) return null;

        // One that is too long has cost its length as well
        _addresses += address?.Length ?? 0;
        if (address?.Length <= MaxAddress && _addresses <= MaxAddresses) return address;

        Warn($"Addresses longer than {MaxAddress} characters, or past {MaxAddresses} in all, were left out.");
        return null;
    }

    /// <summary>What is written, or null when it is longer than one part may be.</summary>
    public string? Written(string part, Action<TextWriter> write)
    {
        using var writer = new LimitedWriter(MaxWritten);
        write(writer);
        cancellationToken.ThrowIfCancellationRequested();

        return Fits(part, writer.Length)
            ? writer.ToString()
            : null;
    }

    /// <summary>Whether a part of this many characters may be written; one that may not is left out.</summary>
    public bool Fits(string part, long characters)
    {
        if (characters <= MaxWritten) return true;

        Warn($"The {part} was left out, it is longer than {MaxWritten} characters.");
        return false;
    }

    public void Warn(string warning)
    {
        if (!_warnings.Contains(warning)) _warnings.Add(warning);
    }

    private static FlintException TooLarge(string message) => new(new FlintError(ErrorCode.TooLarge, message));
}
