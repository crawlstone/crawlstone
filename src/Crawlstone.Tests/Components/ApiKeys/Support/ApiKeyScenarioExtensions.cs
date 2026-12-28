using Crawlstone.Engine.ApiKeys.Secrets;
using Crawlstone.Engine.Infrastructure.Security.Authentication;

namespace Crawlstone.Tests.Components.ApiKeys.Support;

public static class ApiKeyScenarioExtensions
{
    extension(Scenario scenario)
    {
        public void WithBearer(ApiKeySecret secret) => scenario.WithAuthorization($"Bearer {secret.Reveal()}");

        public void WithAuthorization(string value) => scenario.WithRequestHeader("Authorization", value);

        public void WithKeyHeader(ApiKeySecret secret) =>
            scenario.WithRequestHeader(ApiKeyHeaders.Name, secret.Reveal());
    }
}
