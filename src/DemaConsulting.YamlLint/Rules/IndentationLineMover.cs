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
///     Turns the line moves that the walk of the <c>indentation</c> fix recorded into edits of the leading spaces
///     of lines.
/// </summary>
/// <remarks>
///     <para>
///         A line with content moves by the number of characters that the walk recorded. The lines of a scalar
///         that continues on further lines move with the line of the scalar, or as the continuation check expects.
///         A line that has only spaces moves only when it is inside a block scalar and has more spaces than the
///         scalar has content indentation, because the spaces beyond that are content.
///     </para>
///     <para>
///         A comment on a line of its own moves like the content line that it is indented like: the line after it
///         when both have the same indentation, otherwise the line before it. A comment that is indented like
///         neither moves like the line after it, and a comment that follows another comment of its own line moves
///         like that comment, so that the comments of one place stay together. The class is static, stateless, and
///         safe for concurrent use.
///     </para>
/// </remarks>
internal static class IndentationLineMover
{
    /// <summary>
    ///     Plans the edits that move the lines of a document.
    /// </summary>
    /// <param name="document">The document. Must not be <see langword="null"/>.</param>
    /// <param name="shifts">The moves that the walk recorded. Must not be <see langword="null"/>.</param>
    /// <returns>
    ///     The edits in line order, each with the line whose finding causes it. A line whose indentation does not
    ///     change has no edit, and neither has a line that is indented with anything but spaces.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    public static IReadOnlyList<(int Owner, TextEdit Edit)> Plan(SourceDocument document, IndentationShifts shifts)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(shifts);

        // The move and the cause of every line, content first, then the comments between the lines
        var moves = new SortedDictionary<int, (int Delta, int Owner)>();
        foreach (var (line, delta) in shifts.Deltas)
        {
            moves[line] = (delta, shifts.Owners.GetValueOrDefault(line, line));
        }

        MoveComments(document, shifts, moves);

        var edits = new List<(int Owner, TextEdit Edit)>();
        foreach (var (number, (delta, owner)) in moves)
        {
            if (delta == 0 || number < 1 || number > document.Lines.Count)
            {
                continue;
            }

            var block = shifts.Blocks.Cast<BlockScalarLines?>().FirstOrDefault(b => number >= b!.Value.FirstLine && number <= b.Value.LastLine);
            if (Reindent(document.Lines[number - 1], delta, block?.ContentIndent ?? -1) is { } edit)
            {
                edits.Add((owner, edit));
            }
        }

        return edits;
    }

    /// <summary>
    ///     Records how far the comments on lines of their own move.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="shifts">The moves of the lines with content.</param>
    /// <param name="moves">The moves of the lines; receives the moves of the comment lines.</param>
    private static void MoveComments(
        SourceDocument document,
        IndentationShifts shifts,
        SortedDictionary<int, (int Delta, int Owner)> moves)
    {
        var comments = document.Tokens.Comments;
        var contentLines = shifts.ContentLines;
        var lineNumbers = contentLines.Select(line => line.Line).ToArray();
        var commentMoves = new (int Delta, int Owner)?[comments.Count];
        for (var i = 0; i < comments.Count; i++)
        {
            var comment = comments[i];
            if (comment.IsInline)
            {
                continue;
            }

            // A comment follows the comment before it in the same place
            if (comment.PreviousInGap >= 0 && commentMoves[comment.PreviousInGap] is { } previousMove)
            {
                commentMoves[i] = previousMove;
                moves[comment.Start.Line] = previousMove;
                continue;
            }

            var position = Array.BinarySearch(lineNumbers, comment.Start.Line);
            var nextIndex = position < 0 ? ~position : position + 1;
            var previousIndex = (position < 0 ? ~position : position) - 1;
            var raw = comment.Start.Column - 1;
            int? source = null;
            if (nextIndex < contentLines.Count && contentLines[nextIndex].Found == raw)
            {
                source = contentLines[nextIndex].Line;
            }
            else if (previousIndex >= 0 && contentLines[previousIndex].Found == raw)
            {
                source = contentLines[previousIndex].Line;
            }
            else if (nextIndex < contentLines.Count)
            {
                source = contentLines[nextIndex].Line;
            }
            else if (previousIndex >= 0)
            {
                source = contentLines[previousIndex].Line;
            }

            if (source is { } line && shifts.Deltas.TryGetValue(line, out var delta))
            {
                var move = (delta, shifts.Owners.GetValueOrDefault(line, line));
                commentMoves[i] = move;
                moves[comment.Start.Line] = move;
            }
        }
    }

    /// <summary>
    ///     Creates the edit that moves a line.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="delta">The number of characters to move by; negative to the left.</param>
    /// <param name="blockContentIndent">The content indentation of the block scalar that holds the line, or -1.</param>
    /// <returns>The edit, or <see langword="null"/> when the line is not moved.</returns>
    private static TextEdit? Reindent(SourceLine line, int delta, int blockContentIndent)
    {
        var text = line.Text;
        var spaces = 0;
        while (spaces < text.Length && text[spaces] == ' ')
        {
            spaces++;
        }

        // A tab in the indentation cannot be moved; spaces on a line of their own are content only in a block scalar
        var blank = spaces == text.Length;
        if ((spaces < text.Length && text[spaces] is '\t') || (blank && (blockContentIndent < 0 || spaces <= blockContentIndent)))
        {
            return null;
        }

        var target = Math.Max(0, spaces + delta);
        return target == spaces ? null : TextEdit.Replace(line.StartIndex, line.StartIndex + spaces, new string(' ', target));
    }
}
