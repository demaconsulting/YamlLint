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


using System.Buffers;
using System.Text;

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     Writes the value of a quoted scalar that has line breaks as the content of a folded block scalar, for the
///     unsafe fix of the <c>line-length</c> rule that turns such a value into a folded block.
/// </summary>
/// <remarks>
///     <para>
///         A folded block reads one line break between two lines of text as a space, so every line feed of the
///         value is written as a blank line, and one fewer next to a more-indented line (a line that starts with a
///         space or a tab), whose line breaks are kept. A line of text that is too long is broken at its single
///         spaces, which read back as the same space. Leading line feeds are blank lines; the trailing line feeds
///         choose the chomping indicator (<c>-</c> for none, none for one, <c>+</c> for more, with the extra ones
///         as blank lines), and an indentation indicator is added when the first line of text starts with a space
///         or a tab.
///     </para>
///     <para>
///         The writer refuses a value that a folded block cannot hold exactly or within the limits: a character
///         that is not <c>c-printable</c> (a parser may accept it, so this is checked here), a carriage return,
///         next line, line separator, paragraph separator, or byte order mark, a line that ends in a space or tab,
///         a value without text, a run of blank lines longer than allowed, and a line that is still too long. The
///         class is static, stateless, and safe for concurrent use.
///     </para>
/// </remarks>
internal static class FoldedScalarWriter
{
    /// <summary>
    ///     The reason for a value with a character that a folded block cannot hold.
    /// </summary>
    public const string ReasonCharacter = "the value has a character that a folded block cannot hold";

    /// <summary>
    ///     The reason for a value with a line that ends in a space or tab, which a folded block may not keep.
    /// </summary>
    public const string ReasonTrailingWhite = "a line of the value ends in a space or tab";

    /// <summary>
    ///     The reason for a value that is made of line feeds only.
    /// </summary>
    public const string ReasonNoText = "the value has no text";

    /// <summary>
    ///     The reason for a value whose folded block would have too many blank lines in a row.
    /// </summary>
    public const string ReasonBlankLines = "the folded block would have more blank lines in a row than empty-lines allows";

    /// <summary>
    ///     The reason for a value whose folded block would still have a line that is too long.
    /// </summary>
    public const string ReasonTooLong = "a line of the folded block would still be too long";

    /// <summary>
    ///     The reason for a value that needs an indentation indicator that YAML cannot write.
    /// </summary>
    public const string ReasonIndicator = "the folded block would need an indentation indicator above 9";

    /// <summary>
    ///     Writes a value as the content of a folded block scalar.
    /// </summary>
    /// <param name="value">The value, as the parser reads it. Must not be <see langword="null"/>.</param>
    /// <param name="indent">The number of spaces that the content lines are indented by.</param>
    /// <param name="indicator">
    ///     The indentation indicator to write when one is needed: the indent of the content relative to the node
    ///     that the scalar belongs to.
    /// </param>
    /// <param name="max">The longest allowed line, in code points.</param>
    /// <param name="isAccepted">Tells whether a line that is too long is accepted, with its indent. Must not be <see langword="null"/>.</param>
    /// <param name="maxEmptyLines">The most blank lines allowed in a row.</param>
    /// <returns>
    ///     The header (the indicators, starting with <c>&gt;</c>) and the content lines without their indent, of
    ///     which the empty ones are blank lines; or the reason why the value cannot be written.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> or <paramref name="isAccepted"/> is <see langword="null"/>.</exception>
    public static FoldedScalar Write(string value, int indent, int indicator, int max, Func<string, bool> isAccepted, int maxEmptyLines)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(isAccepted);

        // Only characters that a block scalar can hold, and only line feeds as line breaks
        if (!HasOnlyFoldableCharacters(value))
        {
            return FoldedScalar.Refused(ReasonCharacter);
        }

        // The trailing line feeds decide the chomping; the lines before them are the body
        var trailing = value.Length - value.TrimEnd('\n').Length;
        var body = value[..^trailing];
        if (body.Length == 0)
        {
            return FoldedScalar.Refused(ReasonNoText);
        }

        var source = body.Split('\n');
        if (source.Any(line => line.Length > 0 && IsWhite(line[^1])))
        {
            return FoldedScalar.Refused(ReasonTrailingWhite);
        }

        // Write the lines: a line feed between two lines of text is a blank line, and one fewer next to a
        // more-indented line, whose line breaks are kept
        var pad = new string(' ', indent);
        var lines = new List<string>();
        string? previous = null;
        var gap = 0;
        foreach (var line in source)
        {
            if (line.Length == 0)
            {
                gap++;
                continue;
            }

            var blanks = previous is null || IsWhite(line[0]) || IsWhite(previous[0]) ? gap : gap + 1;
            lines.AddRange(Enumerable.Repeat(string.Empty, blanks));
            if (IsWhite(line[0]))
            {
                lines.Add(line);
            }
            else
            {
                var padded = pad + line;
                var breaks = GreedyBreaker.Break(padded, GreedyBreaker.SingleSpaces(padded, indent + 1, padded.Length), max, indent);
                lines.AddRange(GreedyBreaker.Pieces(padded, breaks, indent).Select(piece => piece[indent..]));
            }

            previous = line;
            gap = 0;
        }

        // A kept value ends with the extra line feeds as blank lines
        lines.AddRange(Enumerable.Repeat(string.Empty, Math.Max(0, trailing - 1)));
        if (LongestBlankRun(lines) > maxEmptyLines)
        {
            return FoldedScalar.Refused(ReasonBlankLines);
        }

        if (lines.Any(line => line.Length > 0 && !Fits(pad + line, max, isAccepted)))
        {
            return FoldedScalar.Refused(ReasonTooLong);
        }

        // The header: the indentation indicator when the first line of text starts with white space, and the
        // chomping indicator
        var header = new StringBuilder(">");
        if (IsWhite(source.First(line => line.Length > 0)[0]))
        {
            if (indicator is < 1 or > 9)
            {
                return FoldedScalar.Refused(ReasonIndicator);
            }

            header.Append((char)('0' + indicator));
        }

        header.Append(trailing switch { 0 => "-", 1 => string.Empty, _ => "+" });
        return new FoldedScalar(header.ToString(), lines, null);
    }

    /// <summary>
    ///     Determines whether a value has only characters that a folded block can hold as they are.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>
    ///     <see langword="true"/> when every character is <c>c-printable</c> and none is a carriage return, next
    ///     line, line separator, paragraph separator, or byte order mark, and no surrogate is unpaired.
    /// </returns>
    private static bool HasOnlyFoldableCharacters(string value)
    {
        var span = value.AsSpan();
        while (!span.IsEmpty)
        {
            // An unpaired surrogate is invalid data, which no YAML file can hold
            if (Rune.DecodeFromUtf16(span, out var rune, out var consumed) != OperationStatus.Done || !IsFoldable(rune.Value))
            {
                return false;
            }

            span = span[consumed..];
        }

        return true;
    }

    /// <summary>
    ///     Determines whether a code point can be written in the content of a folded block.
    /// </summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>
    ///     <see langword="true"/> for the <c>c-printable</c> code points of YAML 1.2 other than the carriage return,
    ///     the next line, the line and paragraph separators, and the byte order mark, which YAML 1.1 reads as line
    ///     breaks or which a loader may drop.
    /// </returns>
    private static bool IsFoldable(int codePoint) =>
        codePoint is 0x9 or 0xA or (>= 0x20 and <= 0x7E) or (>= 0xA0 and <= 0xD7FF) or (>= 0xE000 and <= 0xFFFD) or (>= 0x10000 and <= 0x10FFFF)
        && codePoint is not (0x2028 or 0x2029 or 0xFEFF);

    /// <summary>
    ///     Determines whether a character is white space in the sense of YAML: a space or a tab.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for a space or a tab.</returns>
    private static bool IsWhite(char character) => character is ' ' or '\t';

    /// <summary>
    ///     Determines whether a written line fits, or is a line that the rule accepts.
    /// </summary>
    /// <param name="line">The line with its indent.</param>
    /// <param name="max">The longest allowed line, in code points.</param>
    /// <param name="isAccepted">Tells whether a line that is too long is accepted.</param>
    /// <returns><see langword="true"/> when the rule would not report the line.</returns>
    private static bool Fits(string line, int max, Func<string, bool> isAccepted) =>
        GreedyBreaker.CodePoints(line, 0, line.Length) <= max || isAccepted(line);

    /// <summary>
    ///     Finds the longest run of blank lines.
    /// </summary>
    /// <param name="lines">The lines; an empty line is blank.</param>
    /// <returns>The number of blank lines in the longest run; 0 when there is none.</returns>
    private static int LongestBlankRun(List<string> lines)
    {
        var longest = 0;
        var run = 0;
        foreach (var line in lines)
        {
            run = line.Length == 0 ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        return longest;
    }
}

/// <summary>
///     A value written as the content of a folded block scalar, or the reason why it cannot be.
/// </summary>
/// <param name="Header">The indicators of the header, starting with <c>&gt;</c>; empty when the value was refused.</param>
/// <param name="Lines">The content lines without their indent; an empty line is a blank line. Empty when refused.</param>
/// <param name="Reason">Why the value cannot be written, in words for a user; <see langword="null"/> when it was written.</param>
internal sealed record FoldedScalar(string Header, IReadOnlyList<string> Lines, string? Reason)
{
    /// <summary>
    ///     Creates the result for a value that cannot be written.
    /// </summary>
    /// <param name="reason">The reason.</param>
    /// <returns>The refusal.</returns>
    public static FoldedScalar Refused(string reason) => new(string.Empty, [], reason);
}
