using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Features.Proxies;

public class TrustedCertificateTests : UnitTestBase
{
    [Fact]
    public void Given_Another_System_Than_Linux_It_Says_What_The_Test_Needs()
    {
        // Act
        var take = () => TrustedCertificate.On(isLinux: false);

        // Assert
        take.Should().Throw<PlatformNotSupportedException>().WithMessage("This test needs Linux*");
    }
}
