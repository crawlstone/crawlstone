using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Infrastructure.Errors;

/// <summary>
/// The body of every failed <c>/v2</c> request.
/// </summary>
/// <param name="Error">The message of the failure; the SDK reads it as a string.</param>
/// <param name="Code">The error code; the SDK reads it as a string.</param>
/// <param name="Details">The refused fields, empty when the failure names none.</param>
public sealed record CompatErrorBody(string Error, string Code, IReadOnlyList<CompatErrorDetail> Details)
{
    // Written first, as in Firecrawl's own answers
    /// <summary>
    /// Always <c>false</c>.
    /// </summary>
    [JsonPropertyOrder(-1)]
    public bool Success => false;
}
