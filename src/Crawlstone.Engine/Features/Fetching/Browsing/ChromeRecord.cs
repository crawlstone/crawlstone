namespace Crawlstone.Engine.Features.Fetching.Browsing;

// A Chrome that runs, the Crawlstone it belongs to and the folder Chrome made for its profile
internal sealed record ChromeRecord(ProcessIdentity Chrome, ProcessIdentity Owner, string? Profile);
