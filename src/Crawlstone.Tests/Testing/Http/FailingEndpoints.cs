using Wolverine.Http;

namespace Crawlstone.Tests.Testing.Http;

// Two endpoints that throw, one a page and one of the API, for what a caller sees of an unhandled exception
public static class FailingEndpoints
{
    public const string Page = "/test/failure";

    public const string Api = "/api/test/failure";

    public const string Message = "Broken on purpose";

    [WolverineGet(Page)]
    public static string GetPage() => throw new InvalidOperationException(Message);

    [WolverineGet(Api)]
    public static string GetApi() => throw new InvalidOperationException(Message);
}
