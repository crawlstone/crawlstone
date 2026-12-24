namespace Crawlstone.Engine.Features.Activity;

/// <summary>On an API endpoint: every call by a valid key leaves a record, whatever becomes of it.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class RecordedRequestAttribute(RequestKind kind) : Attribute
{
    public RequestKind Kind { get; } = kind;
}
