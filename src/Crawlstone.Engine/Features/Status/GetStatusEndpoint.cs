using Microsoft.AspNetCore.Authorization;
using Wolverine.Http;

namespace Crawlstone.Engine.Features.Status;

public static class GetStatusEndpoint
{
    public const string Route = "/api/v1/status";

    // Anonymous, so a caller can tell a wrong base URL from a wrong key
    [AllowAnonymous]
    [WolverineGet(Route)]
    public static StatusResponse Get(AppVersion version) => new("ok", version.Value);
}
