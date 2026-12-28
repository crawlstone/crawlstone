namespace Crawlstone.Engine.Infrastructure.Errors;

/// <summary>
/// How one error code is answered by the native API and by <c>/v2</c>.
/// </summary>
/// <param name="Code">The name of the code on the wire of the native API.</param>
/// <param name="NativeStatus">The HTTP status of the native API.</param>
/// <param name="Title">The title of the problem+json.</param>
/// <param name="CompatStatus">The HTTP status under <c>/v2</c>.</param>
/// <param name="CompatCode">The code under <c>/v2</c>.</param>
public sealed record ErrorMapping(
    string Code,
    int NativeStatus,
    string Title,
    int CompatStatus,
    string CompatCode);
