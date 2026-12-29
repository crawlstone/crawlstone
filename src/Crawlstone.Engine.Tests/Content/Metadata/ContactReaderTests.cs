using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.Metadata;
using Crawlstone.Engine.Content.Pipeline;

namespace Crawlstone.Engine.Tests.Content.Metadata;

public class ContactReaderTests : UnitTestBase
{
    private readonly PageBudget _budget = new(Ct);

    [Theory]
    [InlineData("""<a href="mailto:office@example.at?subject=a%40b.at">Mail</a>""", "office@example.at")]
    [InlineData("""<a href="MAILTO:a%2Bb@example.at,c@example.at">Mail</a>""", "a+b@example.at", "c@example.at")]
    [InlineData("<p>Write to Anna.Gruber@mail.example.at.</p>", "Anna.Gruber@mail.example.at")]
    [InlineData("<p>a@example.at</p><p>A@Example.at (b@bücher.example)</p>", "a@example.at", "b@bücher.example")]
    [InlineData("<div>a@example.at</div>de<div>b@example.at</div>", "a@example.at", "b@example.at")]
    [InlineData("<p>of<b>fice@exam</b>ple.at</p>", "office@example.at")]
    [InlineData("<p>logo@2x.png a@b a..b@example.at jquery@3.7.1 @handle a@example.at-1</p>")]
    public void Given_A_Page_Its_Valid_Addresses_Are_Listed_Once(string html, params string[] expected)
    {
        // Act
        var emails = ContactReader.Emails(HtmlDom.Parse(html, Ct), _budget);

        // Assert
        emails.Should().Equal(expected);
    }

    [Theory]
    [InlineData("""<a href="tel:+43-512-123456;ext=7">Call</a>""", "+43512123456")]
    [InlineData("""<a href="tel:0043%20512%20123456">Call</a>""", "+43512123456")]
    [InlineData("""<a href="tel:0512123456">Call</a>""")]
    [InlineData("<p>+1 (415) 555-0199 2024</p>", "+14155550199")]
    [InlineData("<p>+43 (0)512 / 123 456</p><p>2024</p>", "+43512123456")]
    [InlineData("<p>+44 20 7946 0958, +442079460958</p>", "+442079460958")]
    [InlineData("<table><tr><td>+43 512 1234</td><td>5678</td></tr></table>", "+435121234")]
    [InlineData("<p>0512 123456, 1+43512123456, +12345, +1234567890123456, +0 512 123 456</p>")]
    public void Given_A_Page_Its_International_Numbers_Are_Listed_Once(string html, params string[] expected)
    {
        // Act
        var numbers = ContactReader.PhoneNumbers(HtmlDom.Parse(html, Ct), _budget);

        // Assert
        numbers.Should().Equal(expected);
    }

    [Theory]
    [InlineData("a")]
    [InlineData("a@")]
    [InlineData("a.")]
    [InlineData("@a.")]
    [InlineData("+4 ")]
    [InlineData("+43 512 ")]
    public void Given_A_Long_Text_Without_Contacts_It_Is_Read_In_Time(string part)
    {
        // Arrange
        var text = string.Concat(Enumerable.Repeat(part, 1_000_000));

        // Act
        var emails = ContactReader.Emails(text, _budget);
        var numbers = ContactReader.PhoneNumbers(text, _budget);

        // Assert
        emails.Should().BeEmpty();
        numbers.Should().BeEmpty();
    }
}
