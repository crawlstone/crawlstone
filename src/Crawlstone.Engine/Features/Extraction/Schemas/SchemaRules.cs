using System.Text;
using System.Text.Json;

namespace Crawlstone.Engine.Features.Extraction.Schemas;

/// <summary>What a caller's JSON Schema may look like, so that a check against it always comes to an end.</summary>
internal sealed class SchemaRules
{
    private const int MaxBytes = 64 * 1_024;

    private const int MaxDepth = 20;

    // The rules name places by their path, and a long name in each of them adds up
    private const int MaxNameLength = 500;

    // Schemas that judge one value one after the other, by `$ref`, `allOf` and the like
    private const int MaxChain = 50;

    private const int MaxNamedPath = 200;

    private readonly JsonElement _root;

    // Each place once, with the longest chain that starts there
    private readonly Dictionary<string, int> _chains = new(StringComparer.Ordinal);

    // A place further in begins a chain of its own, and is judged after this one
    private readonly Queue<SubSchema> _waiting = new();

    private SchemaRules(JsonElement root) => _root = root;

    /// <summary>What is wrong with a schema as a sentence for the caller, or null.</summary>
    public static string? ProblemOf(JsonElement schema)
    {
        if (schema.ValueKind is not JsonValueKind.Object) return "The schema of `json` must be an object.";
        if (Encoding.UTF8.GetByteCount(schema.GetRawText()) > MaxBytes)
            return $"The schema of `json` can have up to {MaxBytes / 1_024} KB.";
        if (!IsReadable(schema, depth: 1))
            return $"The schema of `json` can be {MaxDepth} levels deep. Its names need up to {MaxNameLength} valid "
                + "characters, each once in its object.";

        return new SchemaRules(schema).FindProblem();
    }

    private static bool IsReadable(JsonElement value, int depth) =>
        value.ValueKind switch
        {
            JsonValueKind.Object or JsonValueKind.Array when depth > MaxDepth => false,
            JsonValueKind.String => value.GetTextOrNull() is not null,
            JsonValueKind.Array => value.EnumerateArray().All(item => IsReadable(item, depth + 1)),

            JsonValueKind.Object => HasNames(value)
                && value.EnumerateObject().All(member => IsReadable(member.Value, depth + 1)),

            _ => true
        };

    // The rules would judge one of two values under the same name, and the check read the other
    private static bool HasNames(JsonElement value)
    {
        var known = new HashSet<string>(StringComparer.Ordinal);

        return value
            .EnumerateObject()
            .All(member => member.GetNameOrNull() is { Length: <= MaxNameLength } name && known.Add(name));
    }

    private string? FindProblem()
    {
        _waiting.Enqueue(new SubSchema("#", _root, IsSamePlace: false));

        while (_waiting.TryDequeue(out var next))
        {
            if (Judge(next, above: 0, out _) is { } problem) return problem;
        }

        return null;
    }

    // `chain` is how many schemas judge one value from this one on
    private string? Judge(SubSchema place, int above, out int chain)
    {
        if (_chains.TryGetValue(place.Path, out chain)) return above + chain > MaxChain ? TooLong(place) : null;
        if (above >= MaxChain) return TooLong(place);

        chain = 1;
        var isBoolean = place.Schema.ValueKind is JsonValueKind.True or JsonValueKind.False;
        if (!isBoolean && place.Schema.ValueKind is not JsonValueKind.Object)
            return Invalid(place, "must be a schema");

        if (!isBoolean && JudgeInside(place, above, ref chain) is { } problem) return problem;

        _chains[place.Path] = chain;

        return null;
    }

    private string? JudgeInside(SubSchema place, int above, ref int chain)
    {
        if (KeywordRules.ProblemOf(place.Schema) is { } broken)
            return Invalid(place, broken);

        // From there on `#` would mean another document
        if (place.Path is not "#" && place.Schema.TryGetProperty("$id", out _))
            return Invalid(place, "has an `$id`, which only the whole schema can have");

        if (ReferenceProblemOf(place, above, ref chain) is { } reference) return reference;

        foreach (var part in SchemaKeywords.InsideOf(place.Schema))
        {
            var inner = part with
            {
                Path = place.Path + part.Path
            };

            if (!inner.IsSamePlace) _waiting.Enqueue(inner);
            else if (JudgeLink(inner, above, ref chain) is { } problem) return problem;
        }

        return null;
    }

    private string? ReferenceProblemOf(SubSchema place, int above, ref int chain)
    {
        if (!place.Schema.TryGetProperty("$ref", out var reference)) return null;

        if (reference.ValueKind is not JsonValueKind.String
            || !SchemaPointer.TryResolve(_root, reference.GetString()!, out var path, out var target))
            return Invalid(place, "has a `$ref` that leads to nothing inside the schema");

        return JudgeLink(new SubSchema(path, target, IsSamePlace: true), above, ref chain);
    }

    private string? JudgeLink(SubSchema next, int above, ref int chain)
    {
        if (Judge(next, above + 1, out var rest) is { } problem) return problem;

        chain = Math.Max(chain, rest + 1);

        return null;
    }

    private static string TooLong(SubSchema place) =>
        Invalid(place, $"leads in a circle, or through more than {MaxChain} schemas");

    private static string Invalid(SubSchema place, string problem)
    {
        var told = SchemaPointer.Told(place.Path);
        var path = told.Length > MaxNamedPath
            ? $"{told[..MaxNamedPath]}…"
            : told;

        return $"The schema of `json` is not valid: `{path}` {problem}.";
    }
}
