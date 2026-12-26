namespace Crawlstone.Engine.Infrastructure.Json;

/// <summary>
/// What a <see cref="TaggedConverter{TBase}"/> reads, for whoever explains to a caller why it could not.
/// </summary>
public interface ITaggedConverter
{
    /// <summary>
    /// The record types by the name that tells them apart.
    /// </summary>
    IReadOnlyDictionary<string, Type> Types { get; }

    /// <summary>
    /// Whether a bare string stands for <c>{ "type": ... }</c>.
    /// </summary>
    bool AcceptsName { get; }

    /// <summary>
    /// The member that names the type.
    /// </summary>
    string Tag { get; }
}
