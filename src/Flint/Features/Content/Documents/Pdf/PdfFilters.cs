using System.IO.Compression;
using Flint.Infrastructure.Errors;
using UglyToad.PdfPig.Filters;
using UglyToad.PdfPig.Tokens;

namespace Flint.Features.Content.Documents.Pdf;

// PdfPig unpacks a stream however long it is, and takes one that fills the memory for an empty page
public sealed class PdfFilters : IFilterProvider
{
    private const int MaxUnpackedMegabytes = 200;

    private static readonly IFilterProvider Inner = DefaultFilterProvider.Instance;

    public IReadOnlyList<IFilter> GetFilters(DictionaryToken dictionary) => Limited(Inner.GetFilters(dictionary));

    public IReadOnlyList<IFilter> GetNamedFilters(IReadOnlyList<NameToken> names) =>
        Limited(Inner.GetNamedFilters(names));

    public IReadOnlyList<IFilter> GetAllFilters() => Limited(Inner.GetAllFilters());

    private static IReadOnlyList<IFilter> Limited(IReadOnlyList<IFilter> filters) =>
    [
        .. filters.Select(filter => filter is FlateFilter ? new LimitedFilter(filter) : filter)
    ];

    private sealed class LimitedFilter(IFilter inner) : IFilter
    {
        public bool IsSupported => inner.IsSupported;

        public Memory<byte> Decode(
            Memory<byte> input, DictionaryToken streamDictionary, IFilterProvider filterProvider, int filterIndex)
        {
            CheckSize(input);
            return inner.Decode(input, streamDictionary, filterProvider, filterIndex);
        }

        private static void CheckSize(Memory<byte> input)
        {
            // The two bytes before the packed data say how it was packed
            const int header = 2;
            if (input.Length <= header) return;

            using var packed = new MemoryStream(input[header..].ToArray());
            using var unpacked = new DeflateStream(packed, CompressionMode.Decompress);
            var buffer = new byte[81_920];
            var length = 0L;

            try
            {
                while (unpacked.Read(buffer) is > 0 and var read)
                {
                    length += read;
                    if (length > MaxUnpackedMegabytes * 1024L * 1024) throw TooLarge();
                }
            }
            catch (InvalidDataException)
            {
                // PdfPig takes what comes before the damage
            }
        }

        private static FlintException TooLarge()
        {
            var message = $"A part of the PDF takes more than {MaxUnpackedMegabytes} MB once it is unpacked.";
            return new FlintException(new FlintError(ErrorCode.TooLarge, message));
        }
    }
}
