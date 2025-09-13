using System;
using System.Collections.Generic;
using System.Text;

namespace HtmlToGmi.Html;

public class TableRenderer
{
    private const int DefaultTableWidth = 60;
    private readonly StringBuilder buffer;

    private int columnWidth;

    private readonly Table table;

    public TableRenderer(Table table)
    {
        this.table = table;
        buffer = new StringBuilder();
    }

    public bool RenderCaptionHeading { get; set; } = true;

    public int TableWidth { get; set; } = DefaultTableWidth;

    public string Render()
    {
        if (table.IsEmpty) return "";

        FormatContents();

        if (table.HasCaption)
        {
            if (RenderCaptionHeading) buffer.AppendLine($"### Table: {table.Caption}");
            buffer.AppendLine($"```Table: {table.Caption}");
        }
        else
        {
            buffer.AppendLine("```Table");
        }

        buffer.AppendLine(GenerateDividerLine(table.Rows[0], true));

        for (var i = 0; i < table.Rows.Count; i++)
        {
            var row = table.Rows[i];
            RenderRow(row);
            //are we on the last row?
            buffer.AppendLine(GenerateDividerLine(row, i + 1 == table.Rows.Count));
        }

        buffer.AppendLine("```");
        return buffer.ToString();
    }

    private void RenderRow(Row row)
    {
        for (int lineNum = 0, max = row.LineHeight; lineNum < max; lineNum++)
        {
            var lineBuffer = new StringBuilder();
            for (var cellIndex = 0; cellIndex < row.Cells.Count; cellIndex++)
            {
                //leading edge
                if (cellIndex == 0) lineBuffer.Append("|");
                lineBuffer.Append(row.Cells[cellIndex].FormattedLines[lineNum]);
                lineBuffer.Append("|");
            }

            buffer.AppendLine(lineBuffer.ToString());
        }
    }

    private string GenerateDividerLine(Row row, bool isEdge = false)
    {
        var sb = new StringBuilder();
        sb.Append('+');
        for (var i = 0; i < row.Cells.Count; i++)
        {
            //do we need to leave it open or draw a horizontal line?
            //for the top/bottom edges, we always draw the line
            var cell = row.Cells[i];
            if (!isEdge && cell.RowSpan > 1)
                sb.Append(new string(' ', cell.FormattedWidth));
            else
                sb.Append(new string('-', cell.FormattedWidth));
            //do we need to add some extra for the cells we skipped?
            sb.Append('+');
        }

        return sb.ToString();
    }

    private void FormatContents()
    {
        columnWidth = Math.Max(TableWidth / table.MaxColumns, 15);

        foreach (var row in table.Rows)
        {
            foreach (var cell in row.Cells) cell.FormattedLines = FormatCell(cell, columnWidth);

            var maxHeight = row.LineHeight;

            foreach (var cell in row.Cells) VerticalPad(cell, maxHeight, columnWidth);
        }
    }

    private List<string> FormatCell(Cell cell, int columnWidth)
    {
        //is this a rowspan placeholder?
        if (cell.IsRowSpanHolder) return FormatPlaceholder(cell, columnWidth);

        var input = cell.IsHeader ? cell.Contents.ToUpper() : cell.Contents;
        var maxWidth = columnWidth * cell.ColSpan + (cell.ColSpan - 1);

        var lines = new List<string>();

        var words = input.Split(' ');

        var line = "";
        foreach (var word in words)
        {
            //can the word fit?
            if (word.Length > maxWidth)
            {
                //flush anything still in the buffer
                if (line.Length > 0)
                {
                    lines.Add(PadCell(line.Trim(), maxWidth, cell.IsHeader));
                    line = "";
                }

                var start = 0;
                while (start < word.Length)
                {
                    lines.Add(PadCell(word.Substring(start, Math.Min(maxWidth, word.Length - start)), maxWidth,
                        cell.IsHeader));
                    start += maxWidth;
                }

                continue;
            }

            //will the buffer be to big? if so, flush it
            if ((line + word).Length > maxWidth)
            {
                lines.Add(PadCell(line.Trim(), maxWidth, cell.IsHeader));
                line = "";
            }

            line += word;
            if (word.Length + 1 <= maxWidth) line += " ";
        }

        //flush any remaining in buffer
        if (line.Length > 0) lines.Add(PadCell(line.Trim(), maxWidth, cell.IsHeader));
        return lines;
    }

    private List<string> FormatPlaceholder(Cell cell, int columWidth)
    {
        var maxWidth = columWidth * cell.ColSpan + (cell.ColSpan - 1);
        var ret = new List<string>();
        ret.Add(new string(' ', maxWidth));
        return ret;
    }

    private string PadCell(string s, int length, bool center)
    {
        var counter = 0;
        for (; s.Length < length;)
        {
            counter++;
            if (center && counter % 2 == 1)
                s = " " + s;
            else
                s += " ";
        }

        return s;
    }

    private void VerticalPad(Cell cell, int lines, int width)
    {
        var maxWidth = width * cell.ColSpan + (cell.ColSpan - 1);
        for (; cell.FormattedLines.Count < lines;) cell.FormattedLines.Add(new string(' ', maxWidth));
    }
}