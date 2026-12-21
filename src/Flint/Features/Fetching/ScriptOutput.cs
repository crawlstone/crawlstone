using System.Text.Json;

namespace Flint.Features.Fetching;

public sealed record ScriptOutput(string Type, JsonElement? Value);
