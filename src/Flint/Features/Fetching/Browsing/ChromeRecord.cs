namespace Flint.Features.Fetching.Browsing;

/// <summary>A Chrome that runs, the Flint it belongs to and the folder Chrome made for its profile.</summary>
internal sealed record ChromeRecord(ProcessIdentity Chrome, ProcessIdentity Owner, string? Profile);
