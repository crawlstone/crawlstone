using System.Text;
using Crawlstone.Engine.Features.Content.Documents.Pdf;
using Crawlstone.Engine.Tests.Features.Content.Documents.Support;
using UglyToad.PdfPig.Filters;
using UglyToad.PdfPig.Tokens;

namespace Crawlstone.Engine.Tests.Features.Content.Documents.Pdf;

public class PdfUnpackedSizeTests : UnitTestBase
{
    // Long enough for codes of every width and more than one table
    private static readonly string Text = string.Concat(Enumerable.Range(0, 20_000).Select(number => $"pump {number}, "));

    [Theory]
    [MemberData(nameof(Packings))]
    public void Given_A_Packed_Stream_Its_Size_Is_What_PdfPig_Unpacks(
        IFilter filter, byte[] packed, Dictionary<NameToken, IToken> entries)
    {
        // Arrange
        var stream = StreamOf(entries);

        // Act
        var size = new PdfUnpackedSize(long.MaxValue).Of(filter, packed, stream, 0);
        var unpacked = filter.Decode(packed, stream, DefaultFilterProvider.Instance, 0);

        // Assert
        size.Should().Be(unpacked.Length);
        size.Should().BeGreaterThan(packed.Length);
    }

    public static TheoryData<IFilter, byte[], Dictionary<NameToken, IToken>> Packings() =>
        new()
        {
            { new LzwFilter(), PdfPackings.Lzw(Text), [] },
            { new LzwFilter(), PdfPackings.Lzw(Text, isLate: true), Number(NameToken.EarlyChange, 0) },
            { new LzwFilter(), PdfPackings.LzwSpaces(8), [] },
            { new RunLengthFilter(), PdfPackings.RunLength("pump", 1), [] },
            { new FlateFilter(), PdfPackings.Flate(Encoding.Latin1.GetBytes(Text)), [] },
            { new CcittFaxDecodeFilter(), new byte[200], Number(NameToken.Rows, 100) }
        };

    [Fact]
    public void Given_Text_That_Stands_For_Four_Zeros_A_Sign_It_Counts_As_That_Much()
    {
        // Arrange
        var packed = Encoding.ASCII.GetBytes(new string('z', 1_000) + "~>");
        var filter = new Ascii85Filter();

        // Act
        var size = new PdfUnpackedSize(long.MaxValue).Of(filter, packed, StreamOf([]), 0);
        var unpacked = filter.Decode(packed, StreamOf([]), DefaultFilterProvider.Instance, 0);

        // Assert
        unpacked.Length.Should().Be(4_000);
        size.Should().BeInRange(4_000, 5_100);
    }

    [Fact]
    public void Given_Enough_The_Count_Ends()
    {
        // Act
        var size = new PdfUnpackedSize(1_000).Of(new LzwFilter(), PdfPackings.LzwSpaces(8), StreamOf([]), 0);

        // Assert
        size.Should().BeInRange(1_001, 5_000);
    }

    private static Dictionary<NameToken, IToken> Number(NameToken name, int value) =>
        new()
        {
            [name] = new NumericToken(value)
        };

    private static DictionaryToken StreamOf(Dictionary<NameToken, IToken> parameters)
    {
        var entries = new Dictionary<NameToken, IToken>
        {
            [NameToken.Filter] = NameToken.LzwDecode,
            [NameToken.DecodeParms] = new DictionaryToken(parameters)
        };

        return new DictionaryToken(entries);
    }
}
