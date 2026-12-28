using System.Xml.Linq;

namespace Crawlstone.Engine.Infrastructure.Security.DataProtection;

/// <summary>
/// One key of the Data Protection key ring, as stored in Postgres.
/// </summary>
public sealed class DataProtectionKey
{
    /// <summary>
    /// The name Data Protection gave the key.
    /// </summary>
    public string Id { get; set; } = "";

    /// <summary>
    /// The XML of the key, as Data Protection wrote it.
    /// </summary>
    public string Xml { get; set; } = "";

    /// <summary>
    /// The stored form of a key.
    /// </summary>
    public static DataProtectionKey Of(XElement element, string friendlyName) =>
        new()
        {
            Id = friendlyName,
            Xml = element.ToString(SaveOptions.DisableFormatting)
        };
}
