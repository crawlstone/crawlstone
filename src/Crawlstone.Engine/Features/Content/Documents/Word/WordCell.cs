using DocumentFormat.OpenXml.Wordprocessing;

namespace Crawlstone.Engine.Features.Content.Documents.Word;

/// <summary>A cell with the columns and rows it takes, null where its row has not started.</summary>
public sealed record WordCell(TableCell? Cell, int Columns, int Rows);
