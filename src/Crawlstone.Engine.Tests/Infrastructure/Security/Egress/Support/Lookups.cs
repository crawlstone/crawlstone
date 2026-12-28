using System.Net;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Egress.Support;

// Names of an attacker, whose answers change between two lookups
public static class Lookups
{
    // Somebody else's, so no test dials it: the answer that follows has to stop the request
    private static readonly IPAddress Public = IPAddress.Parse("93.184.215.14");

    extension(SiteResolver resolver)
    {
        public void AnswerPrivate(string name, int afterPublic = 0) =>
            resolver.Answer(
                name, [.. Enumerable.Repeat<IPAddress[]>([Public], afterPublic), [IPAddress.Loopback]]);

        public void AnswerPublic(string name) => resolver.Answer(name, [Public]);

        public int CountOf(string name) => resolver.Lookups.Count(lookup => lookup == name);
    }
}
