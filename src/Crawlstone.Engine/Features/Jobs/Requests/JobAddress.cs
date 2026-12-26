namespace Crawlstone.Engine.Features.Jobs.Requests;

/// <summary>
/// An address a job starts with.
/// </summary>
/// <param name="Url">The address to scrape.</param>
/// <param name="Key">The <see cref="PageKey"/> no other page of the job has.</param>
public sealed record JobAddress(Uri Url, string Key);
