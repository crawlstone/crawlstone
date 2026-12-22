using Flint.Features.Fetching.Judging;
using Flint.Tests.Testing;

namespace Flint.Tests.Features.Fetching.Judging;

public class ScriptTextTests : UnitTestBase
{
    [Theory]
    [InlineData("var a = \"Two words\";", 8)]
    [InlineData("var a = 'It\\'s two', b = \"x y\"", 9)]
    [InlineData("var a = `Over\ntwo lines`;", 12)]
    [InlineData("a(\"\\u003cp class=x\\u003eTwo words\\u003c/p\\u003e\")", 8)]
    [InlineData("a('<p class=\"x y\">Two words</p>')", 8)]
    [InlineData("a('\\u00dcber uns')", 7)]
    [InlineData("a('我们的产品说明。')", 8)]
    [InlineData("a('\\u6211\\u4eec\\u7684\\u4ea7\\u54c1')", 5)]
    [InlineData("a('ようこそ、私たちのお店へ')", 12)]
    [InlineData("a('ยินดีต้อนรับ')", 12)]
    [InlineData("a('请使用JavaScript来打开这个页面')", 20)]
    public void Given_A_Literal_With_Words_Its_Letters_Count(string script, int expected) =>
        ScriptText.CountIn(script).Should().Be(expected);

    // Each of them would hide what follows on the line
    [Theory]
    [InlineData("a=b.replace(/\\//g,c);")]
    [InlineData("a=/^https?:\\/\\//.test(b);")]
    [InlineData("a=b.replace(/'/g,c);")]
    [InlineData("a=b.split(/[/\"]/);")]
    [InlineData("a=b.replace(/\\/*$/,c);")]
    [InlineData("function a(b){return/'/.test(b)}")]
    [InlineData("a=b=>/`/.test(b);")]
    [InlineData("a=b/2;c=d/3;")]
    [InlineData("a=(b+c)/2;")]
    [InlineData("a=b++/2;")]
    [InlineData("a=b[0]/2;")]
    [InlineData("a=myreturn/2;")]
    [InlineData("a=1/* it's */;")]
    public void Given_A_Slash_Before_A_Literal_Its_Letters_Count_All_The_Same(string code) =>
        ScriptText.CountIn($"{code}d=\"Two words\";e=f/2").Should().Be(8);

    [Theory]
    [InlineData("")]
    [InlineData("var a = 'https://a.example/b', c = \"key\";")]
    [InlineData("var a = '.box { color: red }', b = `Hello ${name} you`;")]
    [InlineData("// Don't count this\nvar a = 1;")]
    [InlineData("/* Don't count this */ var a = 1;")]
    [InlineData("a.replace(/'/g, b) // some more words\n")]
    [InlineData("<!-- two words --> var a = 1 / 2 / 3")]
    [InlineData("a('登录'), b('立即购买')")]
    [InlineData("a('https://shop.example/categories/我们的产品说明')")]
    [InlineData("var a = '\\")]
    [InlineData("var a = '\\u12")]
    public void Given_No_Words_For_A_Reader_Nothing_Counts(string script) =>
        ScriptText.CountIn(script).Should().Be(0);

    [Fact]
    public void Given_A_Huge_Script_No_More_Than_A_Thousand_Letters_Are_Its_Developers()
    {
        // Arrange
        var code = string.Concat(Enumerable.Repeat("a=b+c;", 100_000));
        var text = string.Concat(Enumerable.Repeat("d=\"Two words\";", 200));

        // Act
        var count = ScriptText.CountIn(code + text);

        // Assert
        count.Should().Be(600);
    }

    [Theory]
    [InlineData("\"")]
    [InlineData("'\n")]
    [InlineData("/*")]
    [InlineData("` ")]
    [InlineData("\\u")]
    [InlineData("=/[")]
    [InlineData("(/a")]
    [InlineData("=/a/")]
    [InlineData("return ")]
    public async Task Given_Megabytes_Of_A_Mark_That_Opens_Something_They_Are_Read_Once(string mark)
    {
        // Arrange
        var script = string.Concat(Enumerable.Repeat(mark, 3_000_000));

        // Act
        var count = await Task.Run(() => ScriptText.CountIn(script), Ct).WaitAsync(Timeouts.LinearWork, TimeProvider.System, Ct);

        // Assert
        count.Should().Be(0);
    }
}
