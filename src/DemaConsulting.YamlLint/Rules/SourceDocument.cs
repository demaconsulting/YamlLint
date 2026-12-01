// Copyright (c) DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     The line and terminator view of a document that the line-based rules check.
/// </summary>
/// <remarks>
///     The view preserves exactly what is in the text: no newline normalization is applied, so rules that
///     care about line-ending style can see it. Lines end at a line feed; a carriage return directly before
///     the line feed belongs to the terminator (<c>"\r\n"</c>), while a lone carriage return stays inside
///     the line text. A last line without a terminator is still a line, text that ends with a line feed has
///     no extra empty last line, and the empty text has no lines. The token-based rules use a second view,
///     <see cref="Tokens"/>, which is read from the same text on first use; the line view and the rules that
///     use it stay unchanged. <see cref="GetPosition"/> converts an offset into the text to the line and column
///     that rules report. Instances are immutable and safe for concurrent use.
/// </remarks>
internal sealed class SourceDocument
{
    /// <summary>
    ///     The line feed terminator.
    /// </summary>
    private const string LineFeed = "\n";

    /// <summary>
    ///     The carriage return and line feed terminator.
    /// </summary>
    private const string CarriageReturnLineFeed = "\r\n";

    /// <summary>
    ///     The token view, created on first use.
    /// </summary>
    private readonly Lazy<TokenStream> _tokens;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SourceDocument"/> class.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="lines">The lines of the text.</param>
    private SourceDocument(string text, IReadOnlyList<SourceLine> lines)
    {
        Text = text;
        Lines = lines;

        // The token view is built once, on first use, so that the line-based rules never pay for it
        _tokens = new Lazy<TokenStream>(() => TokenStream.Read(this), LazyThreadSafetyMode.ExecutionAndPublication);
    }

    /// <summary>
    ///     Gets the text of the document, without a byte order mark and without newline normalization.
    /// </summary>
    public string Text { get; }

    /// <summary>
    ///     Gets the lines of the document in order; the first has number 1.
    /// </summary>
    public IReadOnlyList<SourceLine> Lines { get; }

    /// <summary>
    ///     Gets the token view of the document: the tokens and comments that the YAML scanner reads from the
    ///     text, with exact positions.
    /// </summary>
    /// <remarks>
    ///     The view is read on first use and is the same instance every time, also when several threads ask
    ///     at once. Reading never throws for text that is not well-formed YAML; see <see cref="TokenStream"/>.
    /// </remarks>
    public TokenStream Tokens => _tokens.Value;

    /// <summary>
    ///     Creates the line view of a text.
    /// </summary>
    /// <param name="text">
    ///     The text of the document. A byte order mark must already have been removed. Must not be
    ///     <see langword="null"/>.
    /// </param>
    /// <returns>The document view; its lines are numbered from 1.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="null"/>.</exception>
    public static SourceDocument Create(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        // Walk the text one line feed at a time; the text after the last line feed is a final line only
        // when it is not empty
        var lines = new List<SourceLine>();
        var start = 0;
        while (start < text.Length)
        {
            var feed = text.IndexOf('\n', start);
            if (feed < 0)
            {
                lines.Add(new SourceLine(lines.Count + 1, text[start..], string.Empty, start));
                break;
            }

            // A carriage return directly before the line feed is part of the terminator, not of the text
            var hasReturn = feed > start && text[feed - 1] == '\r';
            var end = hasReturn ? feed - 1 : feed;
            lines.Add(new SourceLine(
                lines.Count + 1,
                text[start..end],
                hasReturn ? CarriageReturnLineFeed : LineFeed,
                start));
            start = feed + 1;
        }

        // Expose a read-only wrapper so a caller cannot change the lines by casting the list back
        return new SourceDocument(text, lines.AsReadOnly());
    }

    /// <summary>
    ///     Gets the position of an offset into the text: the line and the column, counted in Unicode code
    ///     points, that rules report.
    /// </summary>
    /// <param name="index">
    ///     The 0-based UTF-16 offset into <see cref="Text"/>; <c>Text.Length</c> is allowed and gives the end of
    ///     the text.
    /// </param>
    /// <returns>
    ///     The position. An offset inside a line terminator gives the column just after the last character of
    ///     the line. The end of text that ends with a line break is on the line after the last line, in column 1;
    ///     the end of other text is just after the last character of the last line; the position of the empty
    ///     text is line 1, column 1.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="index"/> is negative or greater than the length of <see cref="Text"/>.</exception>
    public SourcePosition GetPosition(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Text.Length);

        // The empty text has no line, so its end is the start of line 1
        if (Lines.Count == 0)
        {
            return new SourcePosition(index, 1, 1);
        }

        // The end of text that ends with a line break starts a line that does not exist in the line view
        var last = Lines[^1];
        if (index == Text.Length && last.Terminator.Length > 0)
        {
            return new SourcePosition(index, last.Number + 1, 1);
        }

        // Find the last line that starts at or before the offset
        var low = 0;
        var high = Lines.Count - 1;
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            if (Lines[middle].StartIndex <= index)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        // An offset inside the terminator is clamped to the end of the line text
        var line = Lines[low];
        var offset = Math.Min(index - line.StartIndex, line.Text.Length);
        return new SourcePosition(index, line.Number, line.ColumnOf(offset));
    }
}
