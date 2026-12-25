using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Settings;

/// <summary>A secret Crawlstone makes itself, which the feature that uses it registers.</summary>
public interface ISecretRotation
{
    /// <summary>The section that holds the secret and nothing else.</summary>
    string Section { get; }

    /// <summary>The new secret, shown this once; null when the section changed since `expectedRevision`.</summary>
    Task<RotatedSecret?> RotateAsync(int expectedRevision, Caller by, CancellationToken cancellationToken);
}
