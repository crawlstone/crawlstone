namespace Crawlstone.Engine.Extraction.Results;

/// <summary>
/// Whether a model answered as it should, and a sentence about it for whoever set it up.
/// </summary>
public sealed record ModelTrialResult(bool Succeeded, string Message);
