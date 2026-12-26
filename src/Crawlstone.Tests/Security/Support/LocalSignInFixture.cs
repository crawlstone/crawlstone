using Crawlstone.Security.SignIn;
using Microsoft.AspNetCore.Hosting;

namespace Crawlstone.Tests.Security.Support;

// The host without a provider and without the fake admin, as somebody starts it for the first time
public sealed class LocalSignInFixture(PostgresServer server) : FixtureBase(server)
{
    protected override void Configure(IWebHostBuilder builder) =>
        builder.UseSetting(SignInModes.DevelopmentSwitch, "false");
}
