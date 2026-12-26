namespace Crawlstone.Engine.Features.Status;

/// <summary>
/// That Crawlstone answers, and which version.
/// </summary>
/// <param name="Status">Always <c>ok</c>.</param>
/// <param name="Version">The version of the running app.</param>
public sealed record StatusResponse(string Status, string Version);
