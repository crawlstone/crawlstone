using System.Text;
using AngleSharp.Dom;

namespace Crawlstone.Engine.Features.Content.Cleaning;

// TeX, since as plain text `1/|a|` would read `1|a|`
/// <summary>
/// Writes fractions, powers, roots and matrices of MathML as TeX.
/// </summary>
public static class MathTex
{
    private static readonly Dictionary<string, string> Accents = new()
    {
        ["^"] = @"\hat",
        ["~"] = @"\tilde",
        ["¯"] = @"\bar",
        ["→"] = @"\vec",
        ["˙"] = @"\dot"
    };

    // A page nests its elements within 512 levels, so the recursion goes no deeper
    public static string Of(IElement math)
    {
        var tex = new StringBuilder();
        WriteChildren(math, tex);
        return tex.ToString();
    }

    private static void Write(IElement element, StringBuilder tex)
    {
        switch (element.LocalName)
        {
            case "mi" or "mn" or "mo" or "mtext" or "ms":
                tex.Append(element.TextContent.Trim());
                break;

            case "mfrac":
                WriteParts(element, tex, @"\frac{", "}{", "}");
                break;

            case "msup" or "mover" when !IsAccent(element):
                WriteParts(element, tex, "{", "}^{", "}");
                break;

            case "mover":
                tex.Append(Accents[element.Children[1].TextContent.Trim()]).Append('{');
                Write(element.Children[0], tex);
                tex.Append('}');
                break;

            case "msub" or "munder":
                WriteParts(element, tex, "{", "}_{", "}");
                break;

            case "msubsup" or "munderover":
                WriteParts(element, tex, "{", "}_{", "}^{", "}");
                break;

            case "msqrt":
                tex.Append(@"\sqrt{");
                WriteChildren(element, tex);
                tex.Append('}');
                break;

            case "mroot" when element.Children.Length == 2:
                tex.Append(@"\sqrt[");
                Write(element.Children[1], tex);
                tex.Append("]{");
                Write(element.Children[0], tex);
                tex.Append('}');
                break;

            case "mfenced":
                tex.Append(FenceOf(element, "open") ?? "(");
                WriteApart(element, tex, ",");
                tex.Append(FenceOf(element, "close") ?? ")");
                break;

            case "mtr":
                WriteApart(element, tex, " & ");
                tex.Append(@" \\ ");
                break;

            case "annotation" or "annotation-xml":
                break;

            default:
                WriteChildren(element, tex);
                break;
        }
    }

    private static void WriteChildren(IElement element, StringBuilder tex)
    {
        foreach (var child in element.Children)
        {
            Write(child, tex);
        }
    }

    // One mark before, between and after the parts; an element with other parts than it should have is written flat
    private static void WriteParts(IElement element, StringBuilder tex, params ReadOnlySpan<string> marks)
    {
        if (element.Children.Length != marks.Length - 1)
        {
            WriteChildren(element, tex);
            return;
        }

        var index = 0;

        foreach (var child in element.Children)
        {
            tex.Append(marks[index++]);
            Write(child, tex);
        }

        tex.Append(marks[^1]);
    }

    private static void WriteApart(IElement row, StringBuilder tex, string mark)
    {
        var isFirst = true;

        foreach (var part in row.Children)
        {
            if (!isFirst) tex.Append(mark);
            isFirst = false;
            Write(part, tex);
        }
    }

    // A brace is TeX's own
    private static string? FenceOf(IElement element, string name) =>
        element.GetAttribute(name)?.Replace("{", @"\{").Replace("}", @"\}");

    private static bool IsAccent(IElement over) =>
        over.LocalName == "mover"
        && over.Children is { Length: 2 } parts
        && parts[1].LocalName == "mo"
        && Accents.ContainsKey(parts[1].TextContent.Trim());
}
