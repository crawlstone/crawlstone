using System.Text.Json;

namespace Crawlstone.Engine.Features.Fetching;

public sealed record ScriptOutput(string Type, JsonElement? Value);
