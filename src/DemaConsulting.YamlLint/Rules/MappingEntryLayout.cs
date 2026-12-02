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

using System.Text;

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     The text that each entry of a mapping occupies, and the edits that remove or reorder entries: what the
///     fixes of <c>key-duplicates</c> and <c>key-ordering</c> are built from.
/// </summary>
/// <remarks>
///     <para>
///         An entry of a block mapping owns whole lines: the comment lines directly above its key that are not more
///         deeply indented than the key (its leading comments), the lines from the key to the last line of its
///         value (including every comment inside it and a comment at the end of the last line), and the comment
///         lines directly below it that are indented deeper than the key. Blank lines and the comment lines that
///         are separated from the next key by a blank line stay where they are when entries move, so the
///         structure of the groups of a mapping is kept. The first entry of a mapping can share its line with the
///         text before it (<c>- a: 1</c>); that text stays with the first position. An entry of a flow mapping
///         owns the characters from its key to the end of its value; the commas, the blanks, and the comments
///         between entries stay where they are, except that removing an entry also removes the comma that
///         follows it; the comments between the entries are kept, while a comment inside the value of the removed
///         entry goes with the entry.
///     </para>
///     <para>
///         The edits are built against the text that was read. The class is static, stateless, and safe for
///         concurrent use; it performs no I/O.
///     </para>
/// </remarks>
internal static class MappingEntryLayout
{
    /// <summary>
    ///     Reads the text that each entry of a mapping occupies.
    /// </summary>
    /// <param name="document">The document. Must not be <see langword="null"/>.</param>
    /// <param name="mapping">The mapping of the token view of the document. Must not be <see langword="null"/>.</param>
    /// <returns>The layout, or <see langword="null"/> when the text of the entries cannot be told apart safely.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> or <paramref name="mapping"/> is <see langword="null"/>.</exception>
    public static MappingLayout? Read(SourceDocument document, MappingKeys mapping)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(mapping);

        if (mapping.Entries.Count == 0
            || mapping.Entries.Any(e => e.EndTokenIndex > document.Tokens.Tokens.Count || e.KeyTokenIndex >= e.EndTokenIndex))
        {
            return null;
        }

        return mapping.IsFlow ? ReadFlow(document, mapping) : ReadBlock(document, mapping);
    }

    /// <summary>
    ///     Builds the edits that put the entries of a mapping in a new order.
    /// </summary>
    /// <param name="layout">The layout of the mapping. Must not be <see langword="null"/>.</param>
    /// <param name="order">For each position, the index of the entry that goes there. Must not be <see langword="null"/>.</param>
    /// <returns>The edits, none when the order is the one the entries have.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="layout"/> or <paramref name="order"/> is <see langword="null"/>.</exception>
    public static IReadOnlyList<TextEdit> Reorder(MappingLayout layout, IReadOnlyList<int> order)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(order);

        var text = layout.Text;
        var entries = layout.Entries;
        var edits = new List<TextEdit>();
        if (layout.IsFlow)
        {
            // Only the spans of the entries change places; what lies between them stays
            for (var slot = 0; slot < entries.Count; slot++)
            {
                if (order[slot] != slot)
                {
                    var from = entries[order[slot]];
                    var into = entries[slot];
                    edits.Add(TextEdit.Replace(into.KeyStart, into.BodyEnd, text[from.KeyStart..from.BodyEnd]));
                }
            }

            return edits;
        }

        // The text of each position is rebuilt, and the range of the positions that changed is replaced at once
        var originals = new string[entries.Count];
        var rebuilt = new string[entries.Count];
        for (var slot = 0; slot < entries.Count; slot++)
        {
            var into = entries[slot];
            var from = entries[order[slot]];
            originals[slot] = text[into.SliceStart..into.SliceEnd];
            rebuilt[slot] = new StringBuilder()
                .Append(text, into.SliceStart, into.LeadStart - into.SliceStart)
                .Append(text, from.LeadStart, from.LineStart - from.LeadStart)
                .Append(text, into.LineStart, into.KeyStart - into.LineStart)
                .Append(text, from.KeyStart, from.BodyEnd - from.KeyStart)
                .Append(into.Terminator)
                .ToString();
        }

        var first = 0;
        while (first < entries.Count && string.Equals(originals[first], rebuilt[first], StringComparison.Ordinal))
        {
            first++;
        }

        var last = entries.Count - 1;
        while (last > first && string.Equals(originals[last], rebuilt[last], StringComparison.Ordinal))
        {
            last--;
        }

        if (first < entries.Count)
        {
            edits.Add(TextEdit.Replace(
                entries[first].SliceStart,
                entries[last].SliceEnd,
                string.Concat(rebuilt.Skip(first).Take(last - first + 1))));
        }

        return edits;
    }

    /// <summary>
    ///     Builds the edit that removes an entry that is followed by another entry of the same mapping.
    /// </summary>
    /// <param name="layout">The layout of the mapping. Must not be <see langword="null"/>.</param>
    /// <param name="index">The index of the entry to remove; not the last one.</param>
    /// <returns>The edit that removes the entry with its comments, or <see langword="null"/> when the entry is the last one.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="layout"/> is <see langword="null"/>.</exception>
    public static TextEdit? Remove(MappingLayout layout, int index)
    {
        ArgumentNullException.ThrowIfNull(layout);
        if (index < 0 || index >= layout.Entries.Count - 1)
        {
            return null;
        }

        var entry = layout.Entries[index];
        var next = layout.Entries[index + 1];

        // A flow entry goes with the comma and the blanks up to the next entry; the comments in between stay
        if (layout.IsFlow)
        {
            var kept = KeepComments(layout.Text[entry.BodyEnd..next.KeyStart]);
            if (kept.Length == 0)
            {
                return TextEdit.Delete(entry.KeyStart, next.KeyStart);
            }

            // A comment needs a blank in front of its number sign
            var needsBlank = entry.KeyStart > 0 && !char.IsWhiteSpace(layout.Text[entry.KeyStart - 1]);
            return TextEdit.Replace(entry.KeyStart, next.KeyStart, needsBlank ? " " + kept : kept);
        }

        // The first entry of a mapping that shares its line leaves the text before it in place, and the next entry
        // takes its position on that line
        if (index == 0 && layout.FirstSharesLine)
        {
            return TextEdit.Delete(entry.KeyStart, next.LeadStart == next.LineStart ? next.KeyStart : next.LeadStart);
        }

        return TextEdit.Delete(entry.LeadStart, entry.SliceEnd);
    }

    /// <summary>
    ///     Keeps what is left of the text between two entries of a flow mapping when the first entry is removed:
    ///     the comments with their line ends, and the blanks, but not the separating comma.
    /// </summary>
    /// <param name="gap">The text from the end of the removed entry to the start of the next entry: blanks, one comma, and comments.</param>
    /// <returns>The comments and blanks to keep; empty when the gap has no comment.</returns>
    private static string KeepComments(string gap)
    {
        if (!gap.Contains('#', StringComparison.Ordinal))
        {
            return string.Empty;
        }

        // Everything after a number sign is a comment up to the end of its line, a line end included
        var kept = new StringBuilder();
        var afterComment = false;
        var i = 0;
        while (i < gap.Length)
        {
            if (gap[i] == '#')
            {
                var end = gap.IndexOf('\n', i);
                end = end < 0 ? gap.Length : end + 1;
                kept.Append(gap, i, end - i);
                afterComment = true;
                i = end;
            }
            else
            {
                // The blanks after a comment keep the indentation of the next entry; a comma is dropped
                if (gap[i] != ',' && afterComment)
                {
                    kept.Append(gap[i]);
                }

                i++;
            }
        }

        return kept.ToString();
    }

    /// <summary>
    ///     Reads the layout of a flow mapping.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="mapping">The mapping.</param>
    /// <returns>The layout, or <see langword="null"/> when an entry has no text.</returns>
    private static MappingLayout? ReadFlow(SourceDocument document, MappingKeys mapping)
    {
        var tokens = document.Tokens.Tokens;
        var entries = new List<EntryLayout>();
        foreach (var entry in mapping.Entries)
        {
            var start = tokens[entry.KeyTokenIndex].Start.Index;
            var end = start;
            for (var i = entry.KeyTokenIndex; i < entry.EndTokenIndex; i++)
            {
                end = Math.Max(end, tokens[i].End.Index);
            }

            if (end <= start)
            {
                return null;
            }

            entries.Add(new EntryLayout(start, start, start, start, end, string.Empty));
        }

        return new MappingLayout(document.Text, true, false, entries.AsReadOnly());
    }

    /// <summary>
    ///     Reads the layout of a block mapping.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="mapping">The mapping.</param>
    /// <returns>The layout, or <see langword="null"/> when an entry other than the first does not start its line.</returns>
    private static MappingLayout? ReadBlock(SourceDocument document, MappingKeys mapping)
    {
        var tokens = document.Tokens.Tokens;
        var lines = document.Lines;
        var count = mapping.Entries.Count;
        var keyLines = new int[count];
        var lastLines = new int[count];
        for (var i = 0; i < count; i++)
        {
            var entry = mapping.Entries[i];
            keyLines[i] = tokens[entry.KeyTokenIndex].Start.Line;
            lastLines[i] = LastLine(document, entry);
            if (lastLines[i] < keyLines[i] || (i > 0 && keyLines[i] <= lastLines[i - 1]))
            {
                return null;
            }

            // Every entry but the first stands alone on its line
            var line = lines[keyLines[i] - 1];
            var keyStart = tokens[entry.KeyTokenIndex].Start.Index;
            if (i > 0 && !IsBlank(document.Text.AsSpan(line.StartIndex, keyStart - line.StartIndex)))
            {
                return null;
            }
        }

        var firstLine = lines[keyLines[0] - 1];
        var firstKey = tokens[mapping.Entries[0].KeyTokenIndex].Start.Index;
        var sharesLine = !IsBlank(document.Text.AsSpan(firstLine.StartIndex, firstKey - firstLine.StartIndex));
        var keyIndent = firstKey - firstLine.StartIndex;

        // Find the leading comments of each entry, and the deeper comments that belong to the entry before it
        var leadLines = new int[count];
        for (var i = 0; i < count; i++)
        {
            leadLines[i] = keyLines[i];
            if (i == 0 && sharesLine)
            {
                continue;
            }

            var floor = i == 0 ? 0 : lastLines[i - 1];
            while (leadLines[i] - 1 > floor && IsComment(lines[leadLines[i] - 2], out var indent) && indent <= keyIndent)
            {
                leadLines[i]--;
            }

            if (i > 0)
            {
                while (lastLines[i - 1] + 1 < leadLines[i] && IsComment(lines[lastLines[i - 1]], out var deeper) && deeper > keyIndent)
                {
                    lastLines[i - 1]++;
                }
            }
        }

        // The deeper comments below the last entry belong to it as well
        while (lastLines[count - 1] < lines.Count && IsComment(lines[lastLines[count - 1]], out var below) && below > keyIndent)
        {
            lastLines[count - 1]++;
        }

        var entries = new List<EntryLayout>();
        var sliceStart = lines[leadLines[0] - 1].StartIndex;
        for (var i = 0; i < count; i++)
        {
            var key = tokens[mapping.Entries[i].KeyTokenIndex].Start.Index;
            var lineStart = lines[keyLines[i] - 1].StartIndex;
            var last = lines[lastLines[i] - 1];
            var bodyEnd = last.StartIndex + last.Text.Length;
            entries.Add(new EntryLayout(
                sliceStart,
                lines[leadLines[i] - 1].StartIndex,
                lineStart,
                key,
                bodyEnd,
                last.Terminator));
            sliceStart = bodyEnd + last.Terminator.Length;
        }

        return new MappingLayout(document.Text, false, sharesLine, entries.AsReadOnly());
    }

    /// <summary>
    ///     Finds the last line that an entry occupies.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="entry">The entry.</param>
    /// <returns>The number of the last line of the key, the value, and the comments in them.</returns>
    private static int LastLine(SourceDocument document, MappingKeyEntry entry)
    {
        var tokens = document.Tokens.Tokens;
        var last = tokens[entry.KeyTokenIndex].Start.Line;
        for (var i = entry.KeyTokenIndex; i < entry.EndTokenIndex; i++)
        {
            var token = tokens[i];
            if (token.Kind is TokenKind.BlockEnd or TokenKind.BlockMappingStart or TokenKind.BlockSequenceStart)
            {
                continue;
            }

            var line = token.End.Line;

            // A token that ends at the start of a line (a block scalar) ends on the line before
            if (token.End.Index > token.Start.Index && token.End.Column == 1 && line > token.Start.Line)
            {
                line--;
            }

            // The blank lines that follow a block scalar are not part of the entry
            if (token.IsBlockScalar)
            {
                while (line > token.Start.Line && IsBlank(document.Lines[line - 1].Text))
                {
                    line--;
                }
            }

            last = Math.Max(last, line);
        }

        // A token at the very end of the text can be placed on a line that does not exist
        return Math.Min(last, document.Lines.Count);
    }

    /// <summary>
    ///     Determines whether a text is empty or has only blanks.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when every character is a space or a tab.</returns>
    private static bool IsBlank(ReadOnlySpan<char> text) => text.IndexOfAnyExcept(' ', '\t') < 0;

    /// <summary>
    ///     Determines whether a line has nothing but a comment.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="indent">The number of blanks in front of the comment.</param>
    /// <returns><see langword="true"/> when the first character that is not a blank is a number sign.</returns>
    private static bool IsComment(SourceLine line, out int indent)
    {
        indent = 0;
        while (indent < line.Text.Length && line.Text[indent] is ' ' or '\t')
        {
            indent++;
        }

        return indent < line.Text.Length && line.Text[indent] == '#';
    }
}
