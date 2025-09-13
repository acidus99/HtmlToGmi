using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HtmlToGmi.Html;

public class Table
{
    public string Caption = "";
    public List<Row> Rows = new();

    public bool HasCaption
        => Caption.Length > 0;

    public bool IsEmpty
        => Rows.Count == 0;

    /// <summary>
    ///     How many column units wide is this table. Many tables have rows with
    ///     a mismatched number of columns, or too many colspans. Assume that
    ///     the number of column units in the first row is accurate, and trim
    ///     other rows accordingly
    /// </summary>
    public int MaxColumns
        => Rows.Count > 0 ? Rows[0].Cells.Sum(x => x.ColSpan) : 0;
}

public class Row
{
    public List<Cell> Cells = new();

    public bool IsEmpty => Cells.Count == 0;

    public int LineHeight => IsEmpty
        ? 0
        : Cells.Max(x => x.LineHeight);
}

public class Cell
{
    public int ColSpan = 1;

    private string contents = "";

    public List<string> FormattedLines;

    public bool IsHeader = false;

    //is this a dummy cell, only present to hold open a row spanning cell from a row above?
    public bool IsRowSpanHolder = false;

    public int RowSpan = 1;

    public string Contents
    {
        get => contents;
        set => contents = StripZeroWidth(value);
    }

    public int LineHeight
        => FormattedLines?.Count ?? 0;

    public int FormattedWidth
        => FormattedLines?.Count > 0 ? FormattedLines[0].Length : 0;

    /// <summary>
    ///     removes any zero-width unicode characters from the string
    ///     these will mess with our column layout since .Lenth with return a number
    ///     longer than the number of characters that are rendered
    /// </summary>
    /// <param name="s"></param>
    /// <returns></returns>
    private string StripZeroWidth(string s)
    {
        //Replace("\u200b", "") does not appear to work for these unicode characters
        //do it char by char
        var sb = new StringBuilder(s.Length);
        foreach (var c in s)
        {
            if (c == '\u200b' || c == '\ufeff') continue;
            sb.Append(c);
        }

        return sb.ToString();
    }
}