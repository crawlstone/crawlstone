namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// A secret that was just generated.
/// </summary>
/// <param name="Value">The secret in clear.</param>
/// <param name="Revision">
/// The revision of the section that holds it; at a higher one the secret has been replaced.
/// </param>
public sealed record RotatedSecret(string Value, int Revision)
{
    // A record writes every member, and this one ends up in messages
    public override string ToString() => $"a secret, revision {Revision}";
}
