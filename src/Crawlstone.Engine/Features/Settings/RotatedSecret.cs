namespace Crawlstone.Engine.Features.Settings;

/// <summary>A secret just made, and the version of its setting that holds it: a higher one has replaced it.</summary>
public sealed record RotatedSecret(string Value, int Version)
{
    // A record writes every member, and this one ends up in messages
    public override string ToString() => $"a secret, version {Version}";
}
