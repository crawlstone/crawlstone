namespace Crawlstone.Engine.Infrastructure.Errors;

// How one error code is answered by the native API and by /v2
public sealed record ErrorMapping(
    string Code,
    int NativeStatus,
    string Title,
    int CompatStatus,
    string CompatCode);
