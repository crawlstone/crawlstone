using Crawlstone.Engine.Features.Content;
using Crawlstone.Engine.Tests.Features.Content.Support;
using Crawlstone.Engine.Tests.Testing.Corpus;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Features.Content;

// An expected.md changes only in a commit that says why; a difference leaves actual.md beside it
public class CorpusTests : UnitTestBase
{
    public static TheoryData<string> Cases { get; } = [.. CorpusCase.Names];

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Given_A_Page_Of_The_Corpus_Its_Markdown_Is_As_Expected(string name)
    {
        // Arrange
        var page = CorpusCase.Read(name);
        var reader = ContentReaders.New(new FakeTimeProvider());

        // Act
        var content = await reader.ReadAsync(page.Page(name), page.Options(), ContentNeeds.Markdown, Ct);
        var expected = CorpusCase.ExpectedOf(name);
        if (content.Markdown != expected) CorpusCase.WriteActual(name, content.Markdown!);

        // Assert
        content.Markdown.Should().Be(expected);
    }

    [Fact]
    public void Given_The_Corpus_It_Holds_At_Least_Twenty_Cases()
    {
        // Act
        var names = CorpusCase.Names;

        // Assert
        names.Should().HaveCountGreaterThanOrEqualTo(20);
    }
}
