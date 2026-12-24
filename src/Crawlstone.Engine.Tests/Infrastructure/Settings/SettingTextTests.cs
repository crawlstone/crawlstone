using System.Globalization;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Tests.Infrastructure.Settings.Support;

namespace Crawlstone.Engine.Tests.Infrastructure.Settings;

public class SettingTextTests : UnitTestBase
{
    [Theory]
    [InlineData(typeof(bool), " True ", "true")]
    [InlineData(typeof(bool), "false", "false")]
    [InlineData(typeof(int), "007", "7")]
    [InlineData(typeof(int), "-1", "-1")]
    [InlineData(typeof(double), "0.25", "0.25")]
    [InlineData(typeof(string), " text ", "text")]
    [InlineData(typeof(SampleMode), "never", "Never")]
    [InlineData(typeof(string[]), "a\r\n\n b \n", "a\nb")]
    [InlineData(typeof(string[]), "", "")]
    public void A_Readable_Text_Comes_Back_In_Its_One_Form(Type type, string text, string expected)
    {
        // Act
        var value = SettingText.Parse(type, text);

        // Assert
        SettingText.Format(value).Should().Be(expected);
    }

    [Theory]
    [InlineData(typeof(bool), "1")]
    [InlineData(typeof(bool), "")]
    [InlineData(typeof(int), "1.5")]
    [InlineData(typeof(int), "1,000")]
    [InlineData(typeof(int), "2147483648")]
    [InlineData(typeof(double), "0,5")]
    [InlineData(typeof(double), "NaN")]
    [InlineData(typeof(double), "1e999")]
    [InlineData(typeof(SampleMode), "1")]
    [InlineData(typeof(SampleMode), "Sometimes")]
    [InlineData(typeof(string), "a\0b")]
    public void Given_A_Text_That_Is_No_Value_Of_The_Type_It_Is_Refused(Type type, string text)
    {
        // Act
        var value = SettingText.Parse(type, text);

        // Assert
        value.Should().BeNull();
    }

    [Fact]
    public void Given_A_Culture_With_A_Decimal_Comma_Numbers_Keep_The_Point()
    {
        // Arrange
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-AT");

        // Act
        var text = SettingText.Format(0.25);

        // Assert
        text.Should().Be("0.25");
    }
}
