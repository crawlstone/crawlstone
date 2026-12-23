using Crawlstone.Components.Documents;
using Crawlstone.Infrastructure.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Crawlstone.Tests.Components.Documents;

public class AccessDeniedDocumentTests : ComponentTestBase
{
    [Fact]
    public void Names_The_Group_That_Is_Required()
    {
        // Arrange
        const string group = "crawlstone-operators";
        var authentik = new AuthentikOptions
        {
            RequiredGroup = group
        };

        Services.AddSingleton(Options.Create(authentik));
        Services.AddAntiforgery();

        // Act
        var cut = Render<AccessDeniedDocument>(parameters => parameters.AddCascadingValue<HttpContext>(
            new DefaultHttpContext()));

        // Assert
        cut.Find(".document-text").TextContent.Should().Contain($"Authentik group {group}.");
    }
}
