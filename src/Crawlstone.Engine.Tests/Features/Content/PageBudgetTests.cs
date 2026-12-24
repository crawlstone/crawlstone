using Crawlstone.Engine.Features.Content;

namespace Crawlstone.Engine.Tests.Features.Content;

public class PageBudgetTests : UnitTestBase
{
    private static readonly Uri Page = new("https://example.test/");

    private readonly PageBudget _budget = new(Ct);

    [Fact]
    public void Given_An_Address_Past_The_Limit_It_Is_Left_Out_With_One_Warning()
    {
        // Arrange
        var path = new string('a', PageBudget.MaxAddress);

        // Act
        var first = _budget.Address(path, Resolve);
        var second = _budget.Address(path, Resolve);
        var other = _budget.Address("b", Resolve);

        // Assert
        first.Should().BeNull();
        second.Should().BeNull();
        other.Should().Be("https://example.test/b");
        _budget.Warnings.Should().ContainSingle();
    }

    [Fact]
    public void Given_All_Addresses_Used_Up_None_Is_Resolved_Any_More()
    {
        // Arrange
        var path = new string('a', PageBudget.MaxAddress - 1_000);
        var resolved = 0;

        // Act
        var addresses = Enumerable
            .Range(0, 2 * PageBudget.MaxAddresses / path.Length)
            .Select(_ => _budget.Address(path, Counted))
            .ToList();
        var next = _budget.Address("b", Counted);

        // Assert
        addresses[0].Should().NotBeNull();
        next.Should().BeNull();
        resolved.Should().BeLessThan(PageBudget.MaxAddresses / path.Length + 2);
        _budget.Warnings.Should().ContainSingle();

        Uri? Counted(string reference)
        {
            resolved++;
            return Resolve(reference);
        }
    }

    [Fact]
    public void Given_A_Reference_That_Is_No_Address_Nothing_Is_Warned_Of()
    {
        // Act
        var address = _budget.Address("javascript:x()", _ => null);

        // Assert
        address.Should().BeNull();
        _budget.Warnings.Should().BeEmpty();
    }

    [Fact]
    public void Given_More_Nodes_Than_A_Table_May_Add_The_Later_Ones_Still_Fit()
    {
        // Act
        var tooMany = _budget.TryAddNodes(PageBudget.MaxAddedNodes + 1, "too large");
        var all = _budget.TryAddNodes(PageBudget.MaxAddedNodes, "");
        var oneMore = _budget.TryAddNodes(1, "too large");

        // Assert
        tooMany.Should().BeFalse();
        all.Should().BeTrue();
        oneMore.Should().BeFalse();
        _budget.Warnings.Should().Equal("too large");
    }

    [Fact]
    public void Given_A_Part_Past_The_Limit_It_Is_Left_Out_With_A_Warning()
    {
        // Arrange
        var megabyte = new string('a', 1_000_000);

        // Act
        var written = _budget.Written("HTML", WriteTooMuch);

        // Assert
        written.Should().BeNull();
        _budget.Warnings.Should().ContainSingle(warning => warning.StartsWith("The HTML was left out"));

        void WriteTooMuch(TextWriter writer)
        {
            for (var count = 0; count <= PageBudget.MaxWritten / megabyte.Length; count++)
            {
                writer.Write(megabyte);
            }
        }
    }

    private static Uri? Resolve(string reference) => new(Page, reference);
}
