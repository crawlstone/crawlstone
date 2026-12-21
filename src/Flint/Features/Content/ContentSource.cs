using System.Text;

namespace Flint.Features.Content;

/// <summary>A fetched body and what its transport said about it.</summary>
/// <param name="FinalUrl">The address the body came from, after redirects.</param>
/// <param name="ContentType">The `Content-Type` header as sent.</param>
/// <param name="DeclaredEncoding">The header's charset, when it names a known one.</param>
/// <param name="IsRendered">The body is a browser's serialized DOM in UTF-8.</param>
public sealed record ContentSource(
    Uri FinalUrl,
    string? ContentType,
    IReadOnlyDictionary<string, string> Headers,
    byte[] Body,
    Encoding? DeclaredEncoding,
    bool IsRendered);
