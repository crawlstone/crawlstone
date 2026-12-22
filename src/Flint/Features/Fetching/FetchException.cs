using Flint.Infrastructure.Errors;

namespace Flint.Features.Fetching;

/// <summary>A fetch no rung got a page for, with every attempt in order.</summary>
public sealed class FetchException(FlintException cause, IReadOnlyList<FetchAttempt> attempts)
    : FlintException(cause.Error, cause)
{
    public IReadOnlyList<FetchAttempt> Attempts { get; } = attempts;
}
