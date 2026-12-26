using System.Text.Json;
using System.Text.RegularExpressions;
using Crawlstone.Engine.Extraction.Results;

namespace Crawlstone.Engine.Extraction.Schemas;

// Own code, as NJsonSchema ignores `const`, fails on a `$ref` in a definition, and can't be stopped on a slow pattern
internal sealed class SchemaValidator(JsonElement root)
{
    // First few problems only, without names the model made up; fails when the check takes too much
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
