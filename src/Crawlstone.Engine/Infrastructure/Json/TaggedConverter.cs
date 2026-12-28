using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Infrastructure.Json;

// The place of `type` is free, since Postgres reorders the keys of jsonb
/// <summary>
/// Reads and writes one of several records, told apart by a <c>type</c> member.
/// The member may stand anywhere in the object.
/// </summary>
public abstract class TaggedConverter<TBase>(IReadOnlyDictionary<string, Type> types)
    : JsonConverter<TBase>, ITaggedConverter
    where TBase : class
{
    private const string Tag = "type";

    IReadOnlyDictionary<string, Type> ITaggedConverter.Types => types;

    bool ITaggedConverter.AcceptsName => AcceptsName;

    string ITaggedConverter.Tag => Tag;

    // Whether a bare string stands for `{ "type": ... }`
    protected virtual bool AcceptsName => false;

    public override TBase Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType is JsonTokenType.String && AcceptsName)
            return Create(reader.GetString(), [], options);

        var members = ReadObject(ref reader);
        var name = NameOf(members);
        members.Remove(Tag);

        return Create(name, members, options);
    }

    public override void Write(Utf8JsonWriter writer, TBase value, JsonSerializerOptions options)
    {
        var members = JsonSerializer.SerializeToNode(value, value.GetType(), options)!.AsObject();
        var name = types.Single(type => type.Value == value.GetType()).Key;
        members.Insert(0, Tag, name);

        members.WriteTo(writer, options);
    }

    private static JsonObject ReadObject(ref Utf8JsonReader reader) =>
        JsonNode.Parse(ref reader) as JsonObject ?? throw new JsonException("Expected an object");

    private static string? NameOf(JsonObject members)
    {
        try
        {
            return members[Tag] is JsonValue value && value.TryGetValue<string>(out var name)
                ? name
                : null;
        }
        catch (ArgumentException exception)
        {
            // JsonObject reports a member sent twice only on first access
            throw new JsonException("A member is sent twice", exception);
        }
    }

    private TBase Create(string? name, JsonObject members, JsonSerializerOptions options)
    {
        if (name is null || !types.TryGetValue(name, out var type))
            throw new JsonException($"`{Tag}` must be one of {string.Join(", ", types.Keys)}");

        return (TBase)members.Deserialize(type, options)!;
    }
}
