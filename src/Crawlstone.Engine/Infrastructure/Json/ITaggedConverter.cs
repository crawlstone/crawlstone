namespace Crawlstone.Engine.Infrastructure.Json;

/// <summary>What a `TaggedConverter` reads, for whoever explains to a caller why it could not.</summary>
public interface ITaggedConverter
{
    IReadOnlyDictionary<string, Type> Types { get; }

    // Whether a bare string stands for `{ "type": ... }`
    bool AcceptsName { get; }

    // The member that says which
    string Tag { get; }
}
