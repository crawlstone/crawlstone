using System.Text.Json;

namespace Crawlstone.Engine.Features.Extraction.Schemas;

// The parser takes half of a surrogate pair, and only whoever reads that string later fails on it
internal static class JsonText
{
    extension(JsonElement value)
    {
        public string? GetTextOrNull()
        {
            try
            {
                return value.GetString();
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }
    }

    extension(JsonProperty member)
    {
        public string? GetNameOrNull()
        {
            try
            {
                return member.Name;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }
    }
}
