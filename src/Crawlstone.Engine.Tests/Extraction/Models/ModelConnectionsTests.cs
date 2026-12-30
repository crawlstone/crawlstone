using Crawlstone.Engine.Extraction.Models;
using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Tests.Extraction.Support;
using Microsoft.Extensions.AI;

namespace Crawlstone.Engine.Tests.Extraction.Models;

public class ModelConnectionsTests : UnitTestBase
{
    private readonly CountingFactory _clients = new();

    private readonly ModelConnections _connections;

    public ModelConnectionsTests() => _connections = new ModelConnections(_clients, new EagerClock());

    [Fact]
    public void Given_Two_Models_In_Turn_Each_Keeps_Its_Client()
    {
        // Act
        var first = _connections.Get(SettingsOf("a"));
        var second = _connections.Get(SettingsOf("b"));

        // Assert
        second.Should().NotBeSameAs(first);
        _connections.Get(SettingsOf("a")).Should().BeSameAs(first);
        _connections.Get(SettingsOf("b")).Should().BeSameAs(second);
        _clients.Created.Should().Be(2);
    }

    [Fact]
    public void Given_More_Models_Than_It_Keeps_The_One_Unused_The_Longest_Goes()
    {
        // Arrange
        var oldest = _connections.Get(SettingsOf("oldest"));
        var used = _connections.Get(SettingsOf("used"));

        // Act
        for (var index = 0; index < ModelConnections.Most - 1; index++)
        {
            _connections.Get(SettingsOf($"model-{index}"));
            _connections.Get(SettingsOf("used"));
        }

        // Assert
        _connections.Get(SettingsOf("used")).Should().BeSameAs(used);
        _connections.Get(SettingsOf("oldest")).Should().NotBeSameAs(oldest);
    }

    private static LlmOptions SettingsOf(string model) =>
        new()
        {
            BaseUrl = "http://model.test/v1",
            Model = model
        };

    private sealed class CountingFactory : IChatClientFactory
    {
        public int Created { get; private set; }

        public IChatClient Create(ModelAddress address)
        {
            Created++;
            return new ScriptedChatClient();
        }
    }
}
