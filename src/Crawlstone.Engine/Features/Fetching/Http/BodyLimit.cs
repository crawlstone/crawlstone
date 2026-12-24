namespace Crawlstone.Engine.Features.Fetching.Http;

/// <summary>The most bytes read after decompression; a body beyond it is refused, or cut off there.</summary>
internal sealed record BodyLimit(long Bytes, bool CutsOff = false);
