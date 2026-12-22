namespace Flint.Features.Compat;

internal static class RequestOrigins
{
    extension(HttpRequest request)
    {
        /// <summary>The address the caller reached Flint at, without a slash at its end.</summary>
        public string Origin => $"{request.Scheme}://{request.Host}{request.PathBase}";
    }
}
