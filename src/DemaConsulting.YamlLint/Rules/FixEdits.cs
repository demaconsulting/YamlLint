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
///     The edits that more than one fixable rule needs: removing a document marker, and moving the lines of a
///     block to the left when the indicator in front of the block loses spaces.
/// </summary>
/// <remarks>
///     The class is static, stateless, and safe for concurrent use. Every method returns edits against the text
///     of the document it is given and never changes the document.
/// </remarks>
internal static class FixEdits
{
    /// <summary>
    ///     Creates the edit that removes a document marker (<c>---</c> or <c>...</c>).
    /// </summary>
    /// <param name="document">The document. Must not be <see langword="null"/>.</param>
    /// <param name="marker">The token of the marker. Must not be <see langword="null"/>.</param>
    /// <returns>
    ///     An edit that deletes the whole line when nothing but the marker is on it, and otherwise the marker
    ///     with the spaces that follow it, so that a comment or content after the marker stays.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    public static TextEdit RemoveMarker(SourceDocument document, SourceToken marker)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(marker);

        var text = document.Text;
        var line = document.Lines[marker.Start.Line - 1];
        var lineEnd = line.StartIndex + line.Text.Length;

        // Skip the blanks after the marker, which belong to it
        var after = marker.End.Index;
        while (after < lineEnd && text[after] is ' ' or '\t')
        {
            after++;
        }

        // A line of nothing but the marker disappears with its terminator
        var aloneOnLine = after >= lineEnd
            && text.AsSpan(line.StartIndex, marker.Start.Index - line.StartIndex).IndexOfAnyExcept(' ', '\t') < 0;
        return aloneOnLine
            ? TextEdit.Delete(line.StartIndex, lineEnd + line.Terminator.Length)
            : TextEdit.Delete(marker.Start.Index, after);
    }

    /// <summary>
    ///     Adds to a fix that shortens the gap behind an indicator the edits that keep a block, which starts on
    ///     the line of the indicator, in place.
    /// </summary>
    /// <param name="fix">The fix of the gap; its first edit replaces the gap behind the indicator.</param>
    /// <param name="document">The document. Must not be <see langword="null"/>.</param>
    /// <param name="indicator">The indicator token, such as a hyphen or a question mark. Must not be <see langword="null"/>.</param>
    /// <param name="next">The token behind the indicator, which is the start of a block when it has to move. Must not be <see langword="null"/>.</param>
    /// <returns>
    ///     The fix itself when it has no edit, does not shorten the gap, or when the token behind the indicator
    ///     does not start a block collection; otherwise the fix with the <see cref="Reindent"/> edits added, because
    ///     the lines of a block that starts behind the indicator are indented relative to the column of its first
    ///     entry and have to move by the same number of characters.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument other than <paramref name="fix"/> is <see langword="null"/>.</exception>
    public static RuleFix WithReindent(RuleFix fix, SourceDocument document, SourceToken indicator, SourceToken next)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(indicator);
        ArgumentNullException.ThrowIfNull(next);

        if (!fix.IsFixable || next.Kind is not (TokenKind.BlockMappingStart or TokenKind.BlockSequenceStart))
        {
            return fix;
        }

        var gap = fix.Edits[0];
        var shrink = gap.Length - gap.Replacement.Length;
        return shrink <= 0 ? fix : new RuleFix(fix.Finding, [.. fix.Edits, .. Reindent(document, indicator, shrink)]);
    }

    /// <summary>
    ///     Creates the edits that move the lines of the block that belongs to an indicator to the left.
    /// </summary>
    /// <param name="document">The document. Must not be <see langword="null"/>.</param>
    /// <param name="indicator">
    ///     The token in front of the block, such as the hyphen of a sequence entry. Must not be <see langword="null"/>.
    /// </param>
    /// <param name="amount">The number of leading spaces to remove from each line.</param>
    /// <returns>
    ///     One edit for each line after the line of the indicator that is indented deeper than the indicator,
    ///     up to the first line with content that is not; each edit removes at most <paramref name="amount"/>
    ///     spaces and never more than the line has. Empty when <paramref name="amount"/> is not positive.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    public static IEnumerable<TextEdit> Reindent(SourceDocument document, SourceToken indicator, int amount)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(indicator);

        // The indentation of the indicator is what the lines of its block have to exceed
        var indicatorLine = document.Lines[indicator.Start.Line - 1];
        var indicatorIndent = indicator.Start.Index - indicatorLine.StartIndex;
        var edits = new List<TextEdit>();
        if (amount <= 0)
        {
            return edits;
        }

        for (var number = indicator.Start.Line + 1; number <= document.Lines.Count; number++)
        {
            var line = document.Lines[number - 1];
            var indent = 0;
            while (indent < line.Text.Length && line.Text[indent] == ' ')
            {
                indent++;
            }

            // A line of content that is not deeper than the indicator ends the block; a blank line does not
            if (indent < line.Text.Length && indent <= indicatorIndent)
            {
                break;
            }

            var remove = Math.Min(amount, indent);
            if (remove > 0)
            {
                edits.Add(TextEdit.Delete(line.StartIndex, line.StartIndex + remove));
            }
        }

        return edits;
    }
}
