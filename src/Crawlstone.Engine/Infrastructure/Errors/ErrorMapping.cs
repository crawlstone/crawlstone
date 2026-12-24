namespace Crawlstone.Engine.Infrastructure.Errors;

// One row of docs/plan/10-api-and-compat.md §1.1
public sealed record ErrorMapping(
    string Code,
    int NativeStatus,
    string Title,
    int CompatStatus,
    string CompatCode);
