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
///     no extra empty last line, and the empty text has no lines. Later token-based rules extend this type
///     with further views; the line view and the rules that use it stay unchanged. Instances are immutable
///     and safe for concurrent use.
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
    ///     Initializes a new instance of the <see cref="SourceDocument"/> class.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="lines">The lines of the text.</param>
    private SourceDocument(string text, IReadOnlyList<SourceLine> lines)
    {
        Text = text;
        Lines = lines;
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
                lines.Add(new SourceLine(lines.Count + 1, text[start..], string.Empty));
                break;
            }

            // A carriage return directly before the line feed is part of the terminator, not of the text
            var hasReturn = feed > start && text[feed - 1] == '\r';
            var end = hasReturn ? feed - 1 : feed;
            lines.Add(new SourceLine(
                lines.Count + 1,
                text[start..end],
                hasReturn ? CarriageReturnLineFeed : LineFeed));
            start = feed + 1;
        }

        // Expose a read-only wrapper so a caller cannot change the lines by casting the list back
        return new SourceDocument(text, lines.AsReadOnly());
    }
}
