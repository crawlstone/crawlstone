namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>The scrapes that run and those that may. The SDK reads the short names.</summary>
public sealed record CompatConcurrency(int Current, int Max)
{
    public bool Success => true;

    public int Concurrency => Current;

    public int MaxConcurrency => Max;
}
