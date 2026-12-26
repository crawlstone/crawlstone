namespace Crawlstone.Engine.Features.Compat;

internal static class RequestOrigins
{
    extension(HttpRequest request)
    {
        // The address the caller reached Crawlstone at, without a slash at its end
        public string Origin => $"{request.Scheme}://{request.Host}{request.PathBase}";
    }
}
