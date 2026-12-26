namespace Crawlstone.Engine.Features.Activity;

/// <summary>
/// Marks an API endpoint whose every call with a valid key is recorded in the request log.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class RecordedRequestAttribute(RequestKind kind) : Attribute
{
    public RequestKind Kind { get; } = kind;
}
