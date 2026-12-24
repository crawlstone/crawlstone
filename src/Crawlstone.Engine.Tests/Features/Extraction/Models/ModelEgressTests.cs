using System.Net;
using Crawlstone.Engine.Features.Extraction.Models;

namespace Crawlstone.Engine.Tests.Features.Extraction.Models;

public class ModelEgressTests : UnitTestBase
{
    private static readonly Uri Proxy = new("http://proxy.test:3128");

    [Theory]
    [InlineData("https://api.openai.com/v1", false)]
    [InlineData("https://8.8.8.8/v1", false)]
    [InlineData("http://localhost:11434/v1", true)]
    [InlineData("http://ollama:11434/v1", true)]
    [InlineData("http://10.0.0.7/v1", true)]
    [InlineData("http://172.20.0.7/v1", true)]
    [InlineData("http://172.32.0.7/v1", false)]
    [InlineData("http://192.168.1.7/v1", true)]
    [InlineData("http://[fd00::7]/v1", true)]
    public void Only_A_Provider_On_The_Internet_Is_Reached_Through_The_Proxy(string address, bool isDirect)
    {
        // Arrange
        var egress = new ModelEgress(new WebProxy(Proxy));

        // Act
        var way = egress.GetProxy(new Uri(address));

        // Assert
        way.Should().Be(isDirect ? null : Proxy);
        egress.IsBypassed(new Uri(address)).Should().Be(isDirect);
    }
}
