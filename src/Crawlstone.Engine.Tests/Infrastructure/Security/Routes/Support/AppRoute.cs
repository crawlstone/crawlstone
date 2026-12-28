using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.StaticAssets;

namespace Crawlstone.Engine.Tests.Infrastructure.Security.Routes.Support;

// One method of one endpoint, with a path that reaches it
public sealed partial record AppRoute(string Pattern, string Method, RouteEndpoint Endpoint)
{
    public string Path { get; } = Parameter().Replace(Pattern, match => ValueOf(match.Value.Trim('{', '}', '*')));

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
    public bool IsTest => Endpoint.DisplayName?.Contains("Crawlstone.Engine.Tests.") is true;

    public override string ToString() => $"{Method} {Pattern}";

    // An id where nothing else is asked, since an id is also a text
    private static string ValueOf(string parameter) =>
        parameter.TrimEnd('?').Split(':', 2) switch
        {
            [_] or [_, "guid"] => "0198c3a5-7b1e-7000-8000-000000000001",
            [_, "int" or "long"] => "1",
            [_, "alpha"] => "a",
            [_, "file"] => "missing.txt",
            [_, "nonfile"] => "missing",
            _ => throw new NotSupportedException($"Add a value here that {{{parameter}}} takes, or no test reaches it")
        };

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex Parameter();

    [GeneratedRegex(@"^/(api|v2|files|openapi)(/|$)")]
    private static partial Regex ApiPath();
}
