namespace Crawlstone.Engine.Features.Settings;

/// <summary>A secret just made, and the revision of its section that holds it: a higher one has replaced it.</summary>
public sealed record RotatedSecret(string Value, int Revision)
{
    // A record writes every member, and this one ends up in messages
    public override string ToString() => $"a secret, revision {Revision}";
}
