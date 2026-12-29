using System.Text.Json.Serialization;

namespace Crawlstone.Engine.Scrape.Formats;

/// <summary>
/// Asks for the international phone numbers of the page.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PhoneNumbersFormat : FormatRequest;
