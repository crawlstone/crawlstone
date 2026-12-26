namespace Crawlstone.Engine.Features.Fetching.Http;

// The most bytes read after decompression; a body beyond it is refused, or cut off there
internal sealed record BodyLimit(long Bytes, bool CutsOff = false);
