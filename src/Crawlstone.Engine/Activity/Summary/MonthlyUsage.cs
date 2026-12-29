namespace Crawlstone.Engine.Activity.Summary;

/// <summary>
/// What one API key used in a calendar month.
/// </summary>
/// <param name="Month">The start of the month, in UTC.</param>
/// <param name="Requests">
/// The scrapes, searches, maps and pages of jobs that succeeded; the start of a job is none.
/// </param>
/// <param name="Tokens">The tokens language models read and wrote for them.</param>
public sealed record MonthlyUsage(DateTimeOffset Month, long Requests, long Tokens);
