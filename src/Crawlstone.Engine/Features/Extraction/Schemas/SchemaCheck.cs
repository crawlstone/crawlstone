using System.Runtime.InteropServices;
using System.Text.Json;

namespace Crawlstone.Engine.Features.Extraction.Schemas;

/// <summary>One answer under check: what was found, and how much work is left before it gives up.</summary>
internal sealed class SchemaCheck(JsonElement root, CancellationToken cancellationToken)
{
    // A second or so; alternatives within alternatives would double it with every level
    private const int MaxSteps = 500_000;

    // A judge reads up to its whole schema, so a large one costs more
    private const int BytesPerStep = 1_000;

    // Schemas inside schemas on the stack, far from its end
    private const int MaxDepth = 400;

    private const int MaxProblems = 10;

    private readonly List<string> _problems = [];

    private readonly Dictionary<string, JsonElement> _targets = new(StringComparer.Ordinal);

    private int _steps;

    private int _depth;

    // Above zero while only the verdict counts, as for each branch of an `anyOf`
    private int _quiet;

    public IReadOnlyList<string> Problems => _problems;

    public SchemaPatterns Patterns { get; } = new();

    public bool Judge(JsonElement schema, CheckedValue value)
    {
        Work(StepsFor(schema));
        if (schema.ValueKind is JsonValueKind.True) return true;
        if (schema.ValueKind is JsonValueKind.False) return Expect(false, value, "must not be there");
        if (++_depth > MaxDepth) throw ModelFailures.TooMuchToCheck();

        // All of them, so that the model learns every mistake at once
        var fits = ValueKeywords.Fit(this, schema, value)
            & CombinedKeywords.Fit(this, schema, value)
            & (value.Json.ValueKind is not JsonValueKind.Object || ObjectKeywords.Fit(this, schema, value))
            & (value.Json.ValueKind is not JsonValueKind.Array || ArrayKeywords.Fit(this, schema, value));

        _depth--;

        return fits;
    }

    /// <summary>Judges without a word about what is wrong.</summary>
    public bool Fits(JsonElement schema, CheckedValue value)
    {
        _quiet++;
        var fits = Judge(schema, value);
        _quiet--;

        return fits;
    }

    public bool Expect(bool isRight, CheckedValue value, string rule)
    {
        if (!isRight && _quiet == 0 && _problems.Count < MaxProblems) _problems.Add($"`{value.Path}` {rule}.");

        return isRight;
    }

    public JsonElement Resolve(string reference)
    {
        if (_targets.TryGetValue(reference, out var known)) return known;

        SchemaPointer.TryResolve(root, reference, out _, out var target);

        return _targets[reference] = target;
    }

    public static int StepsFor(JsonElement json) => 1 + JsonMarshal.GetRawUtf8Value(json).Length / BytesPerStep;

    public void Work(int steps = 1)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _steps += steps;
        if (_steps > MaxSteps) throw ModelFailures.TooMuchToCheck();
    }
}
