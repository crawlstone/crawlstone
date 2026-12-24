using System.Text.Json;

namespace Crawlstone.Engine.Features.Jobs.Events;

/// <summary>
/// `Request` is what was asked for, readable and without its secrets; `ProtectedRequest` is the same with them,
/// encrypted. The addresses of a batch are in neither: they are the job's pages.
/// </summary>
public sealed record JobStarted(
    JobKind Kind,
    Uri? Url,
    string? Host,
    JsonElement Request,
    string ProtectedRequest,
    Guid? KeyId,
    JobFacade Facade = JobFacade.Native
);
