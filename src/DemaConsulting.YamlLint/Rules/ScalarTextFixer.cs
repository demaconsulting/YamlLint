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

using SharpYaml;
using SharpYaml.Events;

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     Makes the fixes of the line-based rules safe for the text of scalars that span lines: a fix that touches
///     the lines of a multi-line scalar is kept only when every scalar loads to the same value afterwards, and
///     otherwise the rule leaves the scalar as it is and reports why.
/// </summary>
/// <remarks>
///     <para>
///         The whitespace and the blank lines inside a block scalar or a multi-line scalar can be part of its value,
///         so deleting them is a fix only when the value stays the same. <see cref="KeepsValues"/> applies the edits
///         of a rule to a copy of the text and compares the values of all scalars before and after. A fix is never
///         allowed to change how a scalar is written: the edits only delete or add whitespace and line breaks, so a
///         literal or folded block scalar stays literal or folded and a plain or quoted scalar keeps its quotes.
///         What cannot be fixed that way is refused with one of the reasons defined here. One instance serves one
///         document and one analysis. It is not safe for concurrent use.
///     </para>
/// </remarks>
internal sealed class ScalarTextFixer
{
    /// <summary>
    ///     The reason of a refused fix: the spaces at the end of a line of a block scalar.
    /// </summary>
    public const string ReasonBlockSpaces =
        "the spaces at the end of a line of a block scalar are part of its value; remove them by hand if the value may change";

    /// <summary>
    ///     The reason of a refused fix: white space at the end of a line of a multi-line scalar that is part of its value.
    /// </summary>
    public const string ReasonScalarWhitespace =
        "the white space is part of the value of the scalar; remove it by hand if the value may change";

    /// <summary>
    ///     The reason of a refused fix: blank lines inside a block scalar or kept at its end.
    /// </summary>
    public const string ReasonBlockBlankLines =
        "the blank lines in a block scalar (or kept at its end by `+`) are part of its value; remove them by hand if the value may change";

    /// <summary>
    ///     The reason of a refused fix: blank lines inside a multi-line plain or quoted scalar.
    /// </summary>
    public const string ReasonScalarBlankLines =
        "the blank lines in a multi-line scalar are part of its value; remove them by hand if the value may change";

    /// <summary>
    ///     The reason of a refused fix: the missing final line break of a block scalar that ends the file.
    /// </summary>
    public const string ReasonFinalBreak =
        "the final line break of a block scalar that ends the file is part of its value; add it by hand, or use the `-` chomping indicator if the value may change";

    /// <summary>
    ///     The document.
    /// </summary>
    private readonly SourceDocument _document;

    /// <summary>
    ///     The values of the scalars of the document; read when first needed.
    /// </summary>
    private List<string>? _values;

    /// <summary>
    ///     The scalar tokens that span lines, in text order; read when first needed.
    /// </summary>
    private List<SourceToken>? _spanning;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ScalarTextFixer"/> class.
    /// </summary>
    /// <param name="document">The document. Must not be <see langword="null"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is <see langword="null"/>.</exception>
    public ScalarTextFixer(SourceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        _document = document;
    }

    /// <summary>
    ///     Finds the multi-line scalar that contains an offset.
    /// </summary>
    /// <param name="offset">The offset in the text.</param>
    /// <returns>The scalar token, or <see langword="null"/> when the offset is not inside a scalar that spans lines.</returns>
    public SourceToken? ScalarAt(int offset)
    {
        // The scalars that span lines do not overlap, so the one that starts last before the offset is the candidate
        _spanning ??= [.. _document.Tokens.Tokens.Where(token => token.Kind == TokenKind.Scalar && token.Start.Line != token.End.Line)];
        var low = 0;
        var high = _spanning.Count - 1;
        while (low <= high)
        {
            var middle = (low + high) / 2;
            var token = _spanning[middle];
            if (offset < token.Start.Index)
            {
                high = middle - 1;
            }
            else if (offset >= token.End.Index)
            {
                low = middle + 1;
            }
            else
            {
                return token;
            }
        }

        return TrailingBlockScalar(offset);
    }

    /// <summary>
    ///     Finds the block scalar that a last line of only spaces, without a line break, belongs to.
    /// </summary>
    /// <remarks>
    ///     SharpYaml ends the token of a block scalar before such a line when the spaces do not reach the indentation of
    ///     the scalar, and the readers before it ended the token at the end of the text, so that a final line break that
    ///     would change the value of the scalar was refused. The last character of the text is taken as inside the scalar.
    /// </remarks>
    /// <param name="offset">The offset in the text.</param>
    /// <returns>The block scalar token, or <see langword="null"/> when the offset is not the last space of such a line.</returns>
    private SourceToken? TrailingBlockScalar(int offset)
    {
        var text = _document.Text;
        if (offset != text.Length - 1 || text[offset] != ' ' || _spanning is not { Count: > 0 })
        {
            return null;
        }

        var lineStart = text.AsSpan().LastIndexOfAny('\n', '\r') + 1;
        var last = _spanning[^1];
        return text.AsSpan(lineStart).Trim(' ').Length == 0 && last is { ScalarStyle: TokenScalarStyle.Literal or TokenScalarStyle.Folded }
            && last.End.Index >= lineStart
            && ParsedEvents.EndsInDeepSpaces(text)
            ? last
            : null;
    }

    /// <summary>
    ///     Determines whether applying edits leaves the value of every scalar of the document as it is.
    /// </summary>
    /// <param name="edits">The edits.</param>
    /// <returns><see langword="true"/> when the edited text has the same scalar values.</returns>
    public bool KeepsValues(IReadOnlyList<TextEdit> edits)
    {
        _values ??= ValuesOf(_document.Text);
        var text = _document.Text;
        foreach (var edit in edits.OrderByDescending(e => e.Start))
        {
            text = text[..edit.Start] + edit.Replacement + text[edit.End..];
        }

        var after = ValuesOf(text);
        return _values is not null && after is not null && _values.SequenceEqual(after, StringComparer.Ordinal);
    }

    /// <summary>
    ///     Reads the values of the scalars of a text in document order.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The values; <see langword="null"/> when the text does not parse.</returns>
    private static List<string>? ValuesOf(string text)
    {
        var parsed = ParsedEvents.Read(text);
        return parsed.Failure is null ? [.. parsed.Events.OfType<Scalar>().Select(scalar => scalar.Value)] : null;
    }
}
