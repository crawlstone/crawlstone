using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Infrastructure.Errors;

/// <summary>
/// The body of every failed <c>/v2</c> request.
/// </summary>
/// <param name="Error">The message of the failure; the SDK reads it as a string.</param>
/// <param name="Code">The error code; the SDK reads it as a string.</param>
/// <param name="Details">The refused fields, <c>null</c> when the failure names none.</param>
/// <param name="JobId">The id of work that failed on its way, as the request log has it, <c>null</c> otherwise.</param>
public sealed record CompatErrorBody(
    string Error, string Code, IReadOnlyList<CompatErrorDetail>? Details, Guid? JobId)
{
    // Written first, as in Firecrawl's own answers
    /// <summary>
    /// Always <c>false</c>.
    /// </summary>
    [JsonPropertyOrder(-1)]
    public bool Success => false;
}
