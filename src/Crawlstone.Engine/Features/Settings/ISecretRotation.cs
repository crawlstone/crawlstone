using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Features.Settings;

/// <summary>A secret Crawlstone can make a new value of, which the feature that uses it registers.</summary>
public interface ISecretRotation
{
    /// <summary>The setting that holds the secret.</summary>
    string SettingPath { get; }

    /// <summary>The new secret, shown this once; null when the setting changed since `expectedVersion`.</summary>
    Task<RotatedSecret?> RotateAsync(int expectedVersion, Caller by, CancellationToken cancellationToken);
}
