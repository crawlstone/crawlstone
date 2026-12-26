namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>
/// A key got another name.
/// </summary>
/// <param name="OldName">The name before.</param>
/// <param name="NewName">The name from now on.</param>
public sealed record ApiKeyRenamed(string OldName, string NewName);
