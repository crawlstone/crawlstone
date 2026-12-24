using Crawlstone.Engine.Features.ApiKeys;
using Crawlstone.Engine.Infrastructure.Authentication;

namespace Crawlstone.Engine.Tests.Features.ApiKeys.Support;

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
