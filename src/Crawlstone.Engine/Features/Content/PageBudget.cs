using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Content;

/// <summary>
/// Bounds what reading one page may cost.
/// Too many nodes are refused, any other part past its limit is left out with a warning.
/// </summary>
public sealed class PageBudget(CancellationToken cancellationToken)
{
    /// <summary>
    /// Most nodes of a page as it was sent; an element that costs more to read counts as several.
    /// </summary>
    public const int MaxNodes = 600_000;

    public const int AttributesPerNode = 8;

    /// <summary>
    /// Most elements the parser may open again in later blocks, their attributes counted.
    /// </summary>
    public const int MaxReopened = 200_000;

    /// <summary>
    /// Most characters AngleSharp may go through again, all of the page for each <c>&lt;meta&gt;</c>.
    /// </summary>
    public const long MaxSearched = 100_000_000_000;

    /// <summary>
    /// Most nodes tables and code in cells may add to make every row a full line.
    /// </summary>
    public const int MaxAddedNodes = 500_000;

    public const int MaxAddress = 16_384;

    /// <summary>
    /// Most characters of all addresses once they are absolute.
    /// </summary>
    public const int MaxAddresses = 20_000_000;

    /// <summary>
    /// Most characters of one part of the answer.
    /// </summary>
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

    /// <summary>
    /// Counts the attributes of an element as nodes; a few come free with their element.
    /// </summary>
    public void TakeAttributes(int attributes) => TakeNode(attributes / AttributesPerNode);

    /// <summary>
    /// Counts an element of the page that the parser opened again in a later block.
    /// </summary>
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

    /// <summary>
    /// Whether a table may add this many nodes; the warning says what became of one that may not.
    /// </summary>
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

    /// <summary>
    /// The address <c>resolve</c> makes of a reference, or null when it has none or it is past a limit.
    /// </summary>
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

    /// <summary>
    /// What is written, or null when it is longer than one part may be.
    /// </summary>
    public string? Written(string part, Action<TextWriter> write)
    {
        using var writer = new LimitedWriter(MaxWritten);
        write(writer);
        cancellationToken.ThrowIfCancellationRequested();

        return Fits(part, writer.Length)
            ? writer.ToString()
            : null;
    }

    /// <summary>
    /// Whether a part of this many characters may be written; one that may not is left out.
    /// </summary>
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

    private static CrawlstoneException TooLarge(string message) =>
        new(new CrawlstoneError(ErrorCode.TooLarge, message));
}
