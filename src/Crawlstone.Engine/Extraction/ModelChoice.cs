using Crawlstone.Engine.Extraction.Options;

namespace Crawlstone.Engine.Extraction;

/// <summary>
/// The language model for the pages of a caller.
/// </summary>
/// <param name="Settings">How to ask it; ones that name none leave the caller without a model.</param>
/// <param name="Owner">
/// Who brought the model, <c>null</c> for the server's own. All pages of an owner share a part of the places,
/// so a slow model of one holds up nobody else.
/// </param>
public sealed record ModelChoice(LlmOptions Settings, string? Owner = null);
