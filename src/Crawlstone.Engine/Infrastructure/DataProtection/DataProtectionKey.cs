using System.Xml.Linq;

namespace Crawlstone.Engine.Infrastructure.DataProtection;

// One key of the ring, as the XML Data Protection writes
public sealed class DataProtectionKey
{
    public string Id { get; set; } = "";

    public string Xml { get; set; } = "";

    public static DataProtectionKey Of(XElement element, string friendlyName) =>
        new()
        {
            Id = friendlyName,
            Xml = element.ToString(SaveOptions.DisableFormatting)
        };
}
