using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Features.Scraping;

/// <summary>
/// A format a caller asks for: its name alone, or an object with <c>type</c> and the format's options.
/// </summary>
[JsonConverter(typeof(FormatRequestConverter))]
public abstract record FormatRequest;
