using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Robots;
using Marten;
using Microsoft.Extensions.DependencyInjection;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Egress.Support;

public static class KnownRobots
{
    extension(FixtureBase fixture)
    {
        // As an earlier visit leaves it, so nothing is asked of the site before the page itself
        public async Task KnowRobotsOfAsync(Uri url, CancellationToken cancellationToken)
        {
            await using var session = fixture.Host.Services
                .GetRequiredService<IDocumentStore>()
                .LightweightSession();

            session.Store(new RobotsEntry
            {
                Id = Origins.Of(url),
                ExpiresAt = fixture.Clock.GetUtcNow().AddHours(1)
            });

            await session.SaveChangesAsync(cancellationToken);
        }
    }
}
