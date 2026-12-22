using DocumentFormat.OpenXml.Wordprocessing;

namespace Flint.Features.Content.Documents.Word;

/// <summary>A cell as wide as its columns, null where the one above goes on or the row has not started.</summary>
public sealed record WordCell(TableCell? Cell, int Columns);
