namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>
/// The scrapes that run and those that may.
/// </summary>
/// <param name="Current">How many scrapes that callers wait for run now.</param>
/// <param name="Max">How many scrapes may run at once.</param>
public sealed record CompatConcurrency(int Current, int Max)
{
    /// <summary>
    /// Whether the request succeeded; always <c>true</c>, since a failure has another shape.
    /// </summary>
    public bool Success => true;

    /// <summary>
    /// The same as <see cref="Current"/>, under the name the SDK reads.
    /// </summary>
    public int Concurrency => Current;

    /// <summary>
    /// The same as <see cref="Max"/>, under the name the SDK reads.
    /// </summary>
    public int MaxConcurrency => Max;
}
