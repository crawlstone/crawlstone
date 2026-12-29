using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Proxies.Imports;
using Crawlstone.Engine.Proxies.ValueObjects;

namespace Crawlstone.Engine.Tests.Proxies.Imports;

public class ProxyListTests : UnitTestBase
{
    [Theory]
    [InlineData("203.0.113.7:8080", null, null)]
    [InlineData("  203.0.113.7:8080\t", null, null)]
    [InlineData("203.0.113.7:8080:anna:secret", "anna", "secret")]
    [InlineData("203.0.113.7:8080:anna:se:cr@et", "anna", "se:cr@et")]
    [InlineData("anna:secret:203.0.113.7:8080", "anna", "secret")]
    [InlineData("anna:secret@203.0.113.7:8080", "anna", "secret")]
    [InlineData("anna:se@cr:et@203.0.113.7:8080", "anna", "se@cr:et")]
    [InlineData("203.0.113.7:8080@anna:secret", "anna", "secret")]
    [InlineData("203.0.113.7,8080,anna,se:cret", "anna", "se:cret")]
    [InlineData("203.0.113.7;8080;anna;secret", "anna", "secret")]
    [InlineData("203.0.113.7\t8080\tanna\tsecret", "anna", "secret")]
    [InlineData("203.0.113.7:8080,anna,secret", "anna", "secret")]
    [InlineData("203.0.113.7:8080,anna:secret", "anna", "secret")]
    [InlineData("203.0.113.7:8080,anna,se,cret", "anna", "se,cret")]
    [InlineData("anna,secret,203.0.113.7,8080", "anna", "secret")]
    [InlineData("203.0.113.7:8080:anna.b:secret", "anna.b", "secret")]
    [InlineData("203.0.113.7:8080:anna", "anna", null)]
    [InlineData("anna@203.0.113.7:8080", "anna", null)]
    [InlineData("\"203.0.113.7\",\"8080\"", null, null)]
    [InlineData("http://anna:p%40ss%3A@203.0.113.7:8080/", "anna", "p@ss:")]
    [InlineData("http://203.0.113.7:8080:anna:p%40", "anna", "p%40")]
    public void Given_A_Usual_Form_The_Proxy_Is_Read(string line, string? user, string? password)
    {
        // Act
        var list = ProxyList.Parse(line);

        // Assert
        list.Problems.Should().BeEmpty();
        list.Lines.Should().ContainSingle();
        list.Lines[0].Proxy.Should().Be(new ProxyDetails(ProxyScheme.Http, "203.0.113.7", 8080)
        {
            User = user,
            Password = password
        });
    }

    [Theory]
    [InlineData("203.0.113.7:8080:anna:1234", "203.0.113.7", "1234")]
    [InlineData("203.0.113.7:8080@anna:1234", "203.0.113.7", "1234")]
    [InlineData("anna:1234@203.0.113.7:8080", "203.0.113.7", "1234")]
    [InlineData("anna:1234:203.0.113.7:8080", "203.0.113.7", "1234")]
    [InlineData("anna,1234,203.0.113.7,8080", "203.0.113.7", "1234")]
    [InlineData("anna,1234,203.0.113.7:8080", "203.0.113.7", "1234")]
    [InlineData("anna:1234;203.0.113.7:8080", "203.0.113.7", "1234")]
    [InlineData("http://203.0.113.7:8080:anna:1234", "203.0.113.7", "1234")]
    [InlineData("[2001:db8::7]:8080:anna:1234", "2001:db8::7", "1234")]
    [InlineData("anna:1234@[2001:db8::7]:8080", "2001:db8::7", "1234")]
    [InlineData("anna:73910:proxy.test:8080", "proxy.test", "73910")]
    [InlineData("proxy.test:8080:anna:73910", "proxy.test", "73910")]
    [InlineData("anna:73910@proxy.test:8080", "proxy.test", "73910")]
    public void Given_A_Password_Of_Digits_That_Can_Not_Be_The_Port_The_Proxy_Is_Read(
        string line, string host, string password)
    {
        // Act
        var list = ProxyList.Parse(line);

        // Assert
        list.Problems.Should().BeEmpty();
        list.Lines.Should().ContainSingle();
        list.Lines[0].Proxy.Should().Be(new ProxyDetails(ProxyScheme.Http, host, 8080)
        {
            User = "anna",
            Password = password
        });
    }

    [Fact]
    public void Given_An_IPv6_Address_In_Two_Spellings_It_Is_One_Proxy()
    {
        // Arrange
        var list = ProxyList.Parse("[2001:db8:0:0:0:0:0:7]:1080\n[2001:db8::7]:1080");

        // Act
        var import = ProxyImport.Of(list, new HashSet<string>());

        // Assert
        import.New.Should().ContainSingle();
        import.New[0].Proxy.Host.Should().Be("2001:db8::7");
        import.Problems.Should().ContainSingle();
        import.Problems[0].Number.Should().Be(2);
    }

    [Theory]
    [InlineData("socks5://proxy.test:1080", ProxyScheme.Socks5, "proxy.test")]
    [InlineData("socks5h://proxy.test:1080", ProxyScheme.Socks5, "proxy.test")]
    [InlineData("HTTPS://Proxy.Test:1080", ProxyScheme.Https, "proxy.test")]
    [InlineData("proxy.test:1080", ProxyScheme.Socks5, "proxy.test")]
    [InlineData("localhost:1080", ProxyScheme.Socks5, "localhost")]
    [InlineData("[2001:db8::7]:1080:anna:secret", ProxyScheme.Socks5, "2001:db8::7")]
    public void Given_A_Scheme_It_Counts_Before_That_Of_The_List(string line, ProxyScheme scheme, string host)
    {
        // Act
        var list = ProxyList.Parse(line, ProxyScheme.Socks5, country: "at");

        // Assert
        list.Lines.Should().ContainSingle();
        list.Lines[0].Proxy.Host.Should().Be(host);
        list.Lines[0].Proxy.Country.Should().Be("AT");
        list.Lines[0].Proxy.Scheme.Should().Be(scheme);
    }

    [Theory]
    [InlineData("http://anna:7391@203.0.113.7:8080", "203.0.113.7", "anna", "7391")]
    [InlineData("http://anna.b:7391@proxy.test:8080", "proxy.test", "anna.b", "7391")]
    [InlineData("http://anna.b:secret@proxy:8080", "proxy", "anna.b", "secret")]
    [InlineData("http://anna:7391@proxy:8080", "proxy", "anna", "7391")]
    [InlineData("http://anna:se@cr:7391@proxy.test:8080", "proxy.test", "anna", "se@cr:7391")]
    [InlineData("http://token@proxy.test:8080", "proxy.test", "token", null)]
    public void Given_A_Scheme_The_Address_Follows_The_Last_At(
        string line, string host, string user, string? password)
    {
        // Act
        var list = ProxyList.Parse(line);

        // Assert
        list.Problems.Should().BeEmpty();
        list.Lines.Should().ContainSingle();
        list.Lines[0].Proxy.Should().Be(new ProxyDetails(ProxyScheme.Http, host, 8080)
        {
            User = user,
            Password = password
        });
    }

    [Theory]
    [InlineData("hunter2")]
    [InlineData("hunter2:hunter2")]
    [InlineData("ftp://hunter2:hunter2@proxy.test:21")]
    [InlineData("proxy.test:99999:hunter2:hunter2")]
    [InlineData("pro_xy!.test:80:hunter2:hunter2")]
    [InlineData("proxy.test:8080::hunter2")]
    [InlineData("2001:db8::7:hunter2")]
    [InlineData("ip,port,user,hunter2")]
    [InlineData("@:hunter2@")]
    [InlineData("http://anna:7391:hunter2@proxy")]
    [InlineData("http://proxy.test:8080:anna:hunter2@ab")]
    public void Given_A_Line_That_Is_No_Proxy_Its_Number_Is_Named_And_Not_Its_Text(string line)
    {
        // Act
        var list = ProxyList.Parse($"# proxies\n\n{line}\n");

        // Assert
        list.Lines.Should().BeEmpty();
        list.Problems.Should().ContainSingle();
        list.Problems[0].Number.Should().Be(3);
        list.Problems[0].Message.Should().NotContain("hunter2");
    }

    [Theory]
    [InlineData("anna.b:7391:proxy.test:8080")]
    [InlineData("proxy.test:8080:anna.b:7391")]
    [InlineData("anna.b:7391@proxy.test:8080")]
    [InlineData("proxy.test,8080,anna.b,7391")]
    [InlineData("proxy:8080:anna:7391")]
    [InlineData("anna,7391,proxy,8080")]
    [InlineData("anna:7391@proxy.test")]
    [InlineData("anna.b:7391@proxy.test")]
    [InlineData("anna.b:7391@203.0.113.7")]
    [InlineData("anna:7391:203.0.113.7")]
    [InlineData("anna,7391,203.0.113.7")]
    [InlineData("203.0.113.7:8080:anna:p@se.cret:7391")]
    [InlineData("203.0.113.7:8080:anna.b:1234")]
    [InlineData("proxy.test:8080:203.0.113.7:1234")]
    [InlineData("proxy.test:8080:12.34:1234")]
    [InlineData("203.0.113.7:8080:198.51.100.2:1234")]
    [InlineData("proxy.test:80800:anna:7391")]
    [InlineData("proxy.test:80800:anna.b:7391")]
    [InlineData("proxy.test:808000:anna.b:7391")]
    [InlineData("proxy:80800:anna:7391")]
    [InlineData("anna.b:73910:proxy.test:8080")]
    [InlineData("proxy:8080@203.0.113.7:p@se.cret:7391")]
    [InlineData("proxy:80800:anna:p@se.cret:7391")]
    [InlineData("http://203.0.113.7:8080@anna:1234")]
    [InlineData("anna:7391@proxy")]
    [InlineData("anna:7391:proxy")]
    [InlineData("anna,7391,proxy")]
    [InlineData("proxy:anna:7391")]
    [InlineData("anna.b:7391@proxy")]
    [InlineData("proxy.test:8080:anna")]
    [InlineData("anna:se.cret:7391")]
    [InlineData("anna.b:7391@proxy:8080")]
    [InlineData("proxy:8080:anna.b:7391")]
    [InlineData("http://anna.b:7391@proxy:8080")]
    [InlineData("http://proxy.test:8080@anna:7391")]
    [InlineData("http://203.0.113.7@anna:7391")]
    [InlineData("http://proxy.test:8080:anna:p@se.cret:7391")]
    [InlineData("http://proxy.test:8080 anna:p@se.cret:7391")]
    public void Given_A_Password_That_Could_Be_The_Port_The_Line_Is_Refused_Without_Its_Text(string line)
    {
        // Act
        var list = ProxyList.Parse(line);

        // Assert
        list.Lines.Should().BeEmpty();
        list.Problems.Should().Equal(new ProxyLineProblem(
            1,
            "The address and the login can't be told apart. "
            + "Write it as http://user:password@host:port or add this proxy by itself."));
    }

    [Theory]
    [InlineData(ProxyScheme.Http, "Write it as host:port or http://user:password@host:port.")]
    [InlineData(ProxyScheme.Socks5, "Write it as host:port or socks5://user:password@host:port.")]
    public void Given_A_Line_That_Is_No_Proxy_The_Form_That_Works_Is_Named(ProxyScheme scheme, string expected)
    {
        // Act
        var list = ProxyList.Parse("anna", scheme);

        // Assert
        list.Problems.Should().Equal(new ProxyLineProblem(1, expected));
    }

    [Fact]
    public void Given_More_Lines_Than_A_List_Can_Have_It_Is_Refused()
    {
        // Arrange
        var text = string.Join('\n', Enumerable.Repeat("proxy.test:80", ProxyList.MaxLines + 1));
        var parse = () => ProxyList.Parse(text);

        // Act & Assert
        parse.Should().Throw<CrawlstoneException>().Where(refusal => refusal.Error.Code == ErrorCode.InvalidRequest);
    }

    [Theory]
    [InlineData(2_000_000)]
    [InlineData(2_000)]
    [InlineData(200)]
    public void Given_Two_Megabytes_That_Match_No_Form_They_Are_Refused_At_Once(int length)
    {
        // Arrange
        var line = string.Concat(Enumerable.Repeat(":[", length / 2));
        var text = string.Join('\n', Enumerable.Repeat(line, 2_000_000 / (length + 1)).DefaultIfEmpty(line));

        // Act
        var list = ThreadWork.Within(Timeouts.LinearWork, () => ProxyList.Parse(text));

        // Assert
        list.Lines.Should().BeEmpty();
        list.Problems.Should().NotBeEmpty();
    }

    [Fact]
    public void Given_A_Line_Longer_Than_Any_Proxy_It_Is_Refused_Without_Quoting_It()
    {
        // Arrange
        var line = $"proxy.test:80:anna:{new string('s', ProxyList.MaxLineLength)}";

        // Act
        var list = ProxyList.Parse($"{line}\nproxy.test:80");

        // Assert
        list.Lines.Select(read => read.Number).Should().Equal(2);
        list.Problems.Should().Equal(new ProxyLineProblem(1, "A line can have up to 2,000 characters."));
    }

    [Fact]
    public void Given_A_Proxy_Twice_Or_One_That_Is_There_Its_Line_Says_So()
    {
        // Arrange
        var list = ProxyList.Parse("one.test:80\nONE.test:80:\ntwo.test:80:anna:secret\none.test:80:anna:secret");
        var known = new HashSet<string>
        {
            "two.test:80:anna"
        };

        // Act
        var import = ProxyImport.Of(list, known);

        // Assert
        import.New.Select(line => line.Number).Should().Equal(1, 4);
        import.Problems.Should().Equal(
            new ProxyLineProblem(2, "This proxy is in line 1 already."),
            new ProxyLineProblem(3, "This proxy is there already."));
    }
}
