using System.Text.RegularExpressions;
using Crawlstone.Engine.Firecrawl.Jobs;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Tests.Firecrawl.Jobs;

// Firecrawl's patterns are in Rust's syntax
public class CompatPatternsTests : UnitTestBase
{
    [Theory]
    [InlineData("^/blog/[[:alpha:]]+$", "/blog/one", "/blog/1")]
    [InlineData("^/[^[:digit:]/]+$", "/blog", "/2")]
    [InlineData("^/[[:upper:][:digit:]_-]+$", "/A_1-B", "/a")]
    [InlineData("^/[[:punct:]]$", "/]", "/a")]
    [InlineData("^/[][:digit:]]+$", "/]1", "/a")]
    [InlineData("^/(?P<year>[0-9]{4})/", "/2026/a", "/P/a")]
    [InlineData("^/[[:word:]]+/(?P<n>blog)$", "/a_1/blog", "/-/blog")]
    public void Given_A_Pattern_Of_Rust_It_Matches_As_There(string pattern, string match, string other)
    {
        // Act
        var translated = CompatPatterns.Of("includePaths", [pattern]).Single();

        // Assert
        Regex.IsMatch(match, translated).Should().BeTrue(translated);
        Regex.IsMatch(other, translated).Should().BeFalse(translated);
    }

    [Theory]
    [InlineData("blog/.*")]
    [InlineData(@"^/a\[[:x]\]$")]
    [InlineData("[:alpha:]")]
    [InlineData(@"\(?P<n>")]
    [InlineData("[(?P<]")]
    [InlineData(@"^/a--b&&c/[x\[-]$")]
    public void Given_A_Pattern_Both_Read_Alike_It_Stays(string pattern)
    {
        // Act
        var translated = CompatPatterns.Of("includePaths", [pattern]);

        // Assert
        translated.Should().Equal(pattern);
    }

    [Theory]
    [InlineData("[[:^alpha:]]")]
    [InlineData("[[:letters:]]")]
    [InlineData("[a-z&&[^aeiou]]")]
    [InlineData("[x[0-9]]")]
    [InlineData("[^x[]")]
    [InlineData("[a-z--m]")]
    public void Given_A_Set_Dotnet_Reads_Otherwise_The_Pattern_Is_Refused(string pattern)
    {
        // Act
        var translate = () => CompatPatterns.Of("excludePaths", ["/a", pattern]);

        // Assert
        translate.Should().Throw<CrawlstoneException>()
            .Where(failure => failure.Error.Details!.ContainsKey("excludePaths[1]"));
    }
}
