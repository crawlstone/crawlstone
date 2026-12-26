using Crawlstone.Engine.Infrastructure.Errors;
using UglyToad.PdfPig.Filters;
using UglyToad.PdfPig.Tokens;

namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// PdfPig's filters with a limit on how much each unpacks.
/// </summary>
public sealed class PdfFilters : IFilterProvider
{
    // PdfPig unpacks a stream however long it is, and takes one that fills the memory for an empty page
    private const int MaxUnpackedMegabytes = 200;

    private const long MaxUnpackedBytes = MaxUnpackedMegabytes * 1024L * 1024;

    private static readonly PdfUnpackedSize Unpacked = new(MaxUnpackedBytes);

    private static readonly IFilterProvider Inner = DefaultFilterProvider.Instance;

    public IReadOnlyList<IFilter> GetFilters(DictionaryToken dictionary) => Limited(Inner.GetFilters(dictionary));

    public IReadOnlyList<IFilter> GetNamedFilters(IReadOnlyList<NameToken> names) =>
        Limited(Inner.GetNamedFilters(names));

    public IReadOnlyList<IFilter> GetAllFilters() => Limited(Inner.GetAllFilters());

    private static IReadOnlyList<IFilter> Limited(IReadOnlyList<IFilter> filters) =>
        [.. filters.Select(filter => new LimitedFilter(filter))];

    // Each filter of a chain has the limit, so what the next one starts from is bounded as well
    private sealed class LimitedFilter(IFilter inner) : IFilter
    {
        public bool IsSupported => inner.IsSupported;

        public Memory<byte> Decode(
            Memory<byte> input, DictionaryToken streamDictionary, IFilterProvider filterProvider, int filterIndex)
        {
            var size = Unpacked.Of(inner, input, streamDictionary, filterIndex);
            if (size > MaxUnpackedBytes) throw TooLarge();

            return inner.Decode(input, streamDictionary, filterProvider, filterIndex);
        }

        private static CrawlstoneException TooLarge()
        {
            var message = $"A part of the PDF takes more than {MaxUnpackedMegabytes} MB once it is unpacked.";
            return new CrawlstoneException(new CrawlstoneError(ErrorCode.TooLarge, message));
        }
    }
}
