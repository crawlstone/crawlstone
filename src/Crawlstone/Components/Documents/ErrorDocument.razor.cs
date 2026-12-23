using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Extensions;

namespace Crawlstone.Components.Documents;

public partial class ErrorDocument
{
    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = null!;

    // A link, so trying again is always a GET; null when nothing failed and the page was asked for itself
    private string? FailedAddress =>
        HttpContext.Features.Get<IExceptionHandlerPathFeature>() is { } failure
            ? RootedAddress(failure.Path)
            : null;

    // Exactly one leading slash, as "//host" would send the reader to another site
    private string RootedAddress(string path)
    {
        var request = HttpContext.Request;
        var address = UriHelper.BuildRelative(request.PathBase, path, request.QueryString);

        return "/" + address.TrimStart('/');
    }
}
