namespace Crawlstone.Engine.Infrastructure.Security.DataProtection;

/// <summary>
/// The key that encrypts the Data Protection keys in Postgres, and those a rotation replaced.
/// </summary>
public sealed class KeyProtectionOptions
{
    public const string Section = "Encryption";

    /// <summary>
    /// The random text that encrypts the keys, empty for none.
    /// </summary>
    public string Key { get; set; } = "";

    /// <summary>
    /// The texts a rotation replaced, each needed for one start only.
    /// </summary>
    public List<string> PreviousKeys { get; set; } = [];

    /// <summary>
    /// The ids of keys that are gone, with every secret they protect.
    /// </summary>
    public List<string> LostKeys { get; set; } = [];

    /// <summary>
    /// <see cref="Key"/>, <c>null</c> when none is set.
    /// </summary>
    public EncryptionKey? FindCurrentKey() =>
        string.IsNullOrWhiteSpace(Key)
            ? null
            : new EncryptionKey(Key);

    /// <summary>
    /// <see cref="Key"/> and those it replaced.
    /// </summary>
    public IEnumerable<EncryptionKey> Keys() =>
        PreviousKeys
            .Prepend(Key)
            .Where(text => !string.IsNullOrWhiteSpace(text))
            .Select(text => new EncryptionKey(text));
}
