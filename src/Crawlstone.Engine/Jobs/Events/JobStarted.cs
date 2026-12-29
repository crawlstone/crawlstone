using System.Text.Json;
using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Jobs.Events;

/// <summary>
/// A crawl or batch was started.
/// The addresses of a batch are not part of it: they are the job's pages.
/// </summary>
/// <param name="Kind">Whether the job is a crawl or a batch.</param>
/// <param name="Url">The address a crawl starts at, <c>null</c> for a batch.</param>
/// <param name="Host">
/// The host of a crawl's start address or of a batch's first address, <c>null</c> for a batch without one.
/// </param>
/// <param name="Request">The request as it may be shown, without its secrets.</param>
/// <param name="ProtectedRequest">The request with its secrets, encrypted.</param>
/// <param name="KeyId">The API key that started the job, <c>null</c> when none did.</param>
/// <param name="Facade">The API the job was started through.</param>
/// <param name="Warnings">What the caller was told about the start, <c>null</c> when nothing.</param>
public sealed record JobStarted(
    JobKind Kind,
    Uri? Url,
    string? Host,
    JsonElement Request,
    string ProtectedRequest,
    Guid? KeyId,
    JobFacade Facade = JobFacade.Native,
    IReadOnlyList<string>? Warnings = null
);
