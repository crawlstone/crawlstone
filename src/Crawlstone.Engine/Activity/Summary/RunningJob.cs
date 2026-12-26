using Crawlstone.Engine.Activity.Log;

namespace Crawlstone.Engine.Activity.Summary;

/// <summary>
/// A running job and how far it is.
/// </summary>
/// <param name="Id">The id of the job.</param>
/// <param name="Kind"><see cref="RequestKind.Crawl"/> or <see cref="RequestKind.Batch"/>.</param>
/// <param name="Host">The host of the job's URL, <c>null</c> when the job has no URL.</param>
/// <param name="Done">How many pages are finished, failed ones included.</param>
/// <param name="Total">How many pages the job has so far.</param>
public sealed record RunningJob(Guid Id, RequestKind Kind, string? Host, int Done, int Total);
