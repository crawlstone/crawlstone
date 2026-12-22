using DocumentFormat.OpenXml.Wordprocessing;

namespace Flint.Features.Content.Documents.Word;

public sealed record WordCell(TableCell Cell, int Columns, int Rows);
