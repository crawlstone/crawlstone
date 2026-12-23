using System.Text.Json;

namespace Crawlstone.Features.Fetching;

public sealed record ScriptOutput(string Type, JsonElement? Value);
