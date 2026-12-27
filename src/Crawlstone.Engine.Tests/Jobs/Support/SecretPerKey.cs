using Crawlstone.Engine.Tests.Testing.Extensions;

namespace Crawlstone.Engine.Tests.Jobs.Support;

// The setting on at both instances, either of which may deliver, until the test ends
public sealed class SecretPerKey : IDisposable
{
    private const string Setting = "Webhooks:SecretPerKey";

    private readonly JobsFixture _fixture;

    public SecretPerKey(JobsFixture fixture)
    {
        _fixture = fixture;
        Set(true);
    }

    public void Dispose() => Set(false);

    private void Set(bool isOn)
    {
        _fixture.Host.Reconfigure(Setting, isOn);
        _fixture.Other.Reconfigure(Setting, isOn);
    }
}
