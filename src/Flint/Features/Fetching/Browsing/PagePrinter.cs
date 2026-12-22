using System.Text;
using System.Text.Json;
using Microsoft.Playwright;

namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// Prints a page as a PDF and reads it piece by piece: Playwright hands out a PDF as a whole, however large it is.
/// </summary>
internal sealed class PagePrinter(ICDPSession session)
{
    private const int PieceBytes = 256 * 1024;

    /// <summary>The PDF, or null when it has more bytes than allowed; what is left then never leaves Chrome.</summary>
    public async Task<byte[]?> PrintAsync(PdfAction pdf, long mostBytes)
    {
        await PageFonts.WaitAsync(new PageScripts(session));
        var stream = await StartAsync(pdf);

        try
        {
            return await ReadAsync(stream, mostBytes);
        }
        finally
        {
            await CloseAsync(stream);
        }
    }

    private async Task<string> StartAsync(PdfAction pdf)
    {
        var (width, height) = PaperSizes.Of(pdf.Format ?? PaperSizes.Default);
        var printed = await session.SendAsync("Page.printToPDF", new Dictionary<string, object>
        {
            ["paperWidth"] = width,
            ["paperHeight"] = height,
            ["landscape"] = pdf.Landscape,
            ["scale"] = pdf.Scale,
            ["printBackground"] = true,
            ["marginTop"] = 0,
            ["marginBottom"] = 0,
            ["marginLeft"] = 0,
            ["marginRight"] = 0,
            ["transferMode"] = "ReturnAsStream"
        });

        return printed!.Value.GetProperty("stream").GetString()!;
    }

    private async Task<byte[]?> ReadAsync(string stream, long mostBytes)
    {
        using var content = new MemoryStream();

        while (true)
        {
            var piece = await session.SendAsync("IO.read", new Dictionary<string, object>
            {
                ["handle"] = stream,
                ["size"] = PieceBytes
            });

            content.Write(BytesOf(piece!.Value));
            if (content.Length > mostBytes) return null;
            if (piece.Value.GetProperty("eof").GetBoolean()) return content.ToArray();
        }
    }

    private static byte[] BytesOf(JsonElement piece)
    {
        var data = piece.GetProperty("data");

        // An empty last piece is no Base64
        return piece.TryGetProperty("base64Encoded", out var encoded) && encoded.GetBoolean()
            ? data.GetBytesFromBase64()
            : Encoding.Latin1.GetBytes(data.GetString()!);
    }

    private async Task CloseAsync(string stream)
    {
        try
        {
            await session.SendAsync("IO.close", new Dictionary<string, object>
            {
                ["handle"] = stream
            });
        }
        catch (PlaywrightException)
        {
            // The page is gone, and its stream with it
        }
    }
}
