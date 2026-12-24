using System.Text.Json;
using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Features.Extraction.Schemas;

/// <summary>
/// Checks answers against a schema that `SchemaRules` let through. Written for this: NJsonSchema doesn't know `const`,
/// fails on a `$ref` inside a definition, and neither a token nor a slow pattern ends it.
/// </summary>
internal sealed class SchemaValidator(JsonElement root)
{
    /// <summary>
    /// What is wrong with a value, the first few things only; empty when it fits. A name the schema doesn't know is
    /// not repeated, since it comes from the model. Fails when the check takes too much.
    /// </summary>
    public IReadOnlyList<string> ProblemsOf(JsonElement value, CancellationToken cancellationToken)
    {
        var check = new SchemaCheck(root, cancellationToken);

        try
        {
            check.Judge(root, new CheckedValue(value, "$"));

            return check.Problems;
        }
        catch (RegexMatchTimeoutException)
        {
            throw ModelFailures.TooMuchToCheck();
        }
    }
}
