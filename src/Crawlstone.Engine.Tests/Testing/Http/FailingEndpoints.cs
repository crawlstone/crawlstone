using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Engine.Tests.Testing.Http;

// Two endpoints that throw, one of the API and one beside it, for what a caller sees of an unhandled exception
// Open, since what they test is the answer and not who may ask; the Engine opens nothing to a caller without a key
public static class FailingEndpoints
{
    public const string Page = "/test/failure";

    public const string Api = "/api/test/failure";

    public const string Message = "Broken on purpose";

    [WolverineGet(Page)]
    public static string GetPage() => throw new InvalidOperationException(Message);

    [AllowAnonymous]
    [WolverineGet(Api)]
    public static string GetApi() => throw new InvalidOperationException(Message);
}
