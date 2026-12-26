using DocumentFormat.OpenXml.Wordprocessing;

namespace Crawlstone.Engine.Features.Content.Documents.Word;

/// <summary>
/// A cell of a Word table with the columns and rows it takes.
/// </summary>
/// <param name="Cell">The cell, <c>null</c> for the gap before a row that starts further right.</param>
/// <param name="Columns">Number of columns it takes.</param>
/// <param name="Rows">Number of rows it takes.</param>
public sealed record WordCell(TableCell? Cell, int Columns, int Rows);
