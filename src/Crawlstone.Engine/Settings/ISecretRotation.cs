using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Settings.Results;

namespace Crawlstone.Engine.Settings;

/// <summary>
/// Rotates a secret that Crawlstone generates itself.
/// The feature that uses the secret registers the implementation.
/// </summary>
public interface ISecretRotation
{
    /// <summary>
    /// The settings section that holds the secret and nothing else.
    /// </summary>
    EditableSection Section { get; }

    /// <summary>
    /// Generates and stores a new secret.
    /// </summary>
    /// <param name="expectedRevision">The revision of the section the caller saw.</param>
    /// <param name="by">Who asked for the change.</param>
    /// <param name="cancellationToken">Cancels the rotation.</param>
    /// <returns>
    /// The new secret, shown only this once, or <c>null</c> when the section changed since that revision.
    /// </returns>
    Task<RotatedSecret?> RotateAsync(int expectedRevision, Caller by, CancellationToken cancellationToken);
}
