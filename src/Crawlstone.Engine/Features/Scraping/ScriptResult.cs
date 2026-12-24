using System.Text.Json;

namespace Crawlstone.Engine.Features.Scraping;

public sealed record ScriptResult(string Type, JsonElement? Value);
