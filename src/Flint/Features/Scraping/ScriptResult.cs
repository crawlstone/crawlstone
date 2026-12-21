using System.Text.Json;

namespace Flint.Features.Scraping;

public sealed record ScriptResult(string Type, JsonElement? Value);
