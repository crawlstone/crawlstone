namespace Crawlstone.Engine.Fetching.Browsing;

// What a page may take of size and time
internal sealed record PageLimits(long Bytes, TimeSpan Quiet, TimeSpan LongestSettle, TimeSpan LongestAction);
