using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.StaticAssets;

namespace Flint.Tests.Security.Routes.Support;

// One method of one endpoint, with a path that reaches it
public sealed partial record AppRoute(string Pattern, string Method, RouteEndpoint Endpoint)
{
    // What the pattern's parameters take: an id for all of them, since an id is also a text
    private const string Value = "0198c3a5-7b1e-7000-8000-000000000001";

    public string Path { get; } = Parameter().Replace(Pattern, Value);

    public bool IsAnonymous => Endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null;

    // Styles, scripts and fonts, which say nothing of the app's data
    public bool IsStaticAsset => Endpoint.Metadata.GetMetadata<StaticAssetDescriptor>() is not null;

    public bool ChecksAntiforgery => Endpoint.Metadata.GetMetadata<IAntiforgeryMetadata>()?.RequiresValidation is true;

    public bool IsUnsafe => !HttpMethods.IsGet(Method) && !HttpMethods.IsHead(Method) && !HttpMethods.IsOptions(Method);

    // Blazor's own, whose circuit starts only with what a page of the same session holds
    public bool IsCircuit => Pattern.StartsWith("/_blazor");

    // Written out here, or a prefix the app forgets would be forgotten by the tests too
    public bool IsApi => ApiPath().IsMatch(Pattern);

    // Endpoints of the tests' own assembly
    public bool IsTest => TestPath().IsMatch(Pattern);

    public override string ToString() => $"{Method} {Pattern}";

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex Parameter();

    [GeneratedRegex(@"^/(api|v2|files|openapi)(/|$)")]
    private static partial Regex ApiPath();

    [GeneratedRegex(@"^(/api|/v2)?/test/")]
    private static partial Regex TestPath();
}
