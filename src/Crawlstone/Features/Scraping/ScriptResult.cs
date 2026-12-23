using System.Text.Json;

namespace Crawlstone.Features.Scraping;

public sealed record ScriptResult(string Type, JsonElement? Value);
