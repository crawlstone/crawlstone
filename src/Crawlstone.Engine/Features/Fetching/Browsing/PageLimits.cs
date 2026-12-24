namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>What a page may take of size and time.</summary>
internal sealed record PageLimits(long Bytes, TimeSpan Quiet, TimeSpan LongestSettle, TimeSpan LongestAction);
