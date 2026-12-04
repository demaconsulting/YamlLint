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
///     A place where a line may be broken: the white space that a line break replaces.
/// </summary>
/// <remarks>
///     The part of the line before <see cref="Start"/> stays on the line and the part from <see cref="End"/> moves
///     to a new line, so the white space between them disappears; an empty range is a place between two
///     characters. A break point is an immutable value.
/// </remarks>
/// <param name="Start">The index in the line text of the first character that the break removes.</param>
/// <param name="End">The index in the line text after the last character that the break removes.</param>
internal readonly record struct BreakPoint(int Start, int End);

/// <summary>
///     Chooses where to break a line that is too long, so that the pieces are as full as possible.
/// </summary>
/// <remarks>
///     <para>
///         The algorithm is greedy: it takes the last break point that keeps the first piece within the limit,
///         then does the same for the rest of the line, where every piece after the first starts with an indent.
///         A piece that is longer than the limit because it has no break point before the limit is broken at the
///         next break point when it is a single word (and not when it holds several words, which means the break
///         points that the caller offered are not the ones that matter). Widths are counted in Unicode code points,
///         like the line-length rule does.
///     </para>
///     <para>
///         The class is static, stateless, and safe for concurrent use.
///     </para>
/// </remarks>
internal static class GreedyBreaker
{
    /// <summary>
    ///     Chooses the break points for a line.
    /// </summary>
    /// <param name="line">The text of the line, without its terminator. Must not be <see langword="null"/>.</param>
    /// <param name="candidates">
    ///     The places where the line may be broken, in order and not overlapping. Must not be <see langword="null"/>.
    /// </param>
    /// <param name="max">The longest allowed piece, in code points.</param>
    /// <param name="indent">The number of spaces that every piece after the first starts with.</param>
    /// <returns>The chosen break points in order; empty when no break helps.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="line"/> or <paramref name="candidates"/> is <see langword="null"/>.</exception>
    public static IReadOnlyList<BreakPoint> Break(string line, IReadOnlyList<BreakPoint> candidates, int max, int indent)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(candidates);

        var breaks = new List<BreakPoint>();
        var from = 0;
        var first = true;
        var next = 0;
        while (true)
        {
            // The last candidate that keeps the piece within the limit, and the first one that does not
            var best = -1;
            var j = next;
            while (j < candidates.Count && Width(line, from, candidates[j].Start, first, indent) <= max)
            {
                best = j;
                j++;
            }

            if (j == candidates.Count && Width(line, from, line.Length, first, indent) <= max)
            {
                break;
            }

            if (best >= 0)
            {
                breaks.Add(candidates[best]);
                from = candidates[best].End;
                next = best + 1;
                first = false;
            }
            else if (j < candidates.Count && IsSingleWord(line, from, candidates[j].Start))
            {
                // A word that is longer than a line cannot be helped, but it can be put on a line of its own
                breaks.Add(candidates[j]);
                from = candidates[j].End;
                next = j + 1;
                first = false;
            }
            else
            {
                break;
            }
        }

        return breaks;
    }

    /// <summary>
    ///     Counts the code points of a part of a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="start">The index of the first character.</param>
    /// <param name="end">The index after the last character.</param>
    /// <returns>The number of code points; a surrogate pair counts once.</returns>
    public static int CodePoints(string text, int start, int end)
    {
        var count = 0;
        for (var i = start; i < end; i++)
        {
            if (!(char.IsLowSurrogate(text[i]) && i > start && char.IsHighSurrogate(text[i - 1])))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>
    ///     Finds the index in a text of the character at a given number of code points from the start.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="codePoints">The number of code points to skip.</param>
    /// <returns>The index; the length of the text when it has no more code points.</returns>
    public static int IndexOfCodePoint(string text, int codePoints)
    {
        var index = 0;
        for (var skipped = 0; skipped < codePoints && index < text.Length; skipped++)
        {
            index += char.IsHighSurrogate(text[index]) && index + 1 < text.Length && char.IsLowSurrogate(text[index + 1]) ? 2 : 1;
        }

        return index;
    }

    /// <summary>
    ///     Finds the single spaces in a part of a line: spaces that have no space or tab next to them, which are the
    ///     only places where a line break of a plain, quoted, or folded scalar reads back as the same one space.
    /// </summary>
    /// <param name="text">The text of the line. Must not be <see langword="null"/>.</param>
    /// <param name="start">The first index to look at; values below 1 are treated as 1, so a leading space never counts.</param>
    /// <param name="end">The index after the last index to look at; a trailing space never counts.</param>
    /// <returns>A break point for each single space, in order.</returns>
    public static List<BreakPoint> SingleSpaces(string text, int start, int end)
    {
        var points = new List<BreakPoint>();
        for (var i = Math.Max(start, 1); i < end && i + 1 < text.Length; i++)
        {
            if (text[i] == ' ' && text[i - 1] is not (' ' or '\t') && text[i + 1] is not (' ' or '\t'))
            {
                points.Add(new BreakPoint(i, i + 1));
            }
        }

        return points;
    }

    /// <summary>
    ///     Splits a line at break points into the lines that the breaks make.
    /// </summary>
    /// <param name="text">The text of the line. Must not be <see langword="null"/>.</param>
    /// <param name="breaks">The break points, in order. Must not be <see langword="null"/>.</param>
    /// <param name="indent">The number of spaces that every piece after the first starts with.</param>
    /// <returns>The pieces with their indents; the first piece is the text up to the first break.</returns>
    public static List<string> Pieces(string text, IReadOnlyList<BreakPoint> breaks, int indent)
    {
        var pieces = new List<string>();
        var from = 0;
        foreach (var point in breaks)
        {
            pieces.Add((pieces.Count == 0 ? string.Empty : new string(' ', indent)) + text[from..point.Start]);
            from = point.End;
        }

        pieces.Add((pieces.Count == 0 ? string.Empty : new string(' ', indent)) + text[from..]);
        return pieces;
    }

    /// <summary>
    ///     Measures a piece of the line.
    /// </summary>
    /// <param name="line">The text of the line.</param>
    /// <param name="from">The index where the piece starts.</param>
    /// <param name="to">The index where the piece ends.</param>
    /// <param name="first">Whether the piece is the first one, which has no added indent.</param>
    /// <param name="indent">The indent of the pieces after the first.</param>
    /// <returns>The width in code points, with the indent.</returns>
    private static int Width(string line, int from, int to, bool first, int indent) =>
        (first ? 0 : indent) + CodePoints(line, from, to);

    /// <summary>
    ///     Determines whether a piece of the line is one word, which can only be moved as a whole.
    /// </summary>
    /// <param name="line">The text of the line.</param>
    /// <param name="from">The index where the piece starts.</param>
    /// <param name="to">The index where the piece ends.</param>
    /// <returns><see langword="true"/> when the piece has no space after its leading spaces.</returns>
    private static bool IsSingleWord(string line, int from, int to) =>
        line.AsSpan(from, to - from).TrimStart(' ').IndexOf(' ') < 0;
}
