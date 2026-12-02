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
using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Fixing;

/// <summary>
///     Applies a set of text edits to a text at once, and collects edits that do not conflict.
/// </summary>
/// <remarks>
///     <para>
///         All edits refer to the original text, so applying them is independent of their order: they are sorted
///         by position and written in one pass. <see cref="Apply"/> rejects edits that conflict or lie outside the
///         text, which a correct caller never passes, because the engine collects the edits with
///         <see cref="TryAdd"/> first.
///     </para>
///     <para>
///         An instance collects the accepted edits of one pass and is not safe for concurrent use; the static
///         <see cref="Apply"/> is stateless and safe for concurrent use.
///     </para>
/// </remarks>
internal sealed class TextEditor
{
    /// <summary>
    ///     The accepted edits, sorted by start and then by length.
    /// </summary>
    private readonly List<TextEdit> _accepted = [];

    /// <summary>
    ///     Gets the accepted edits in text order.
    /// </summary>
    public IReadOnlyList<TextEdit> Edits => _accepted;

    /// <summary>
    ///     Adds the edits of one fix when none of them conflicts with an accepted edit or with another edit of
    ///     the same fix.
    /// </summary>
    /// <param name="edits">The edits of the fix. Must not be <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when all edits were accepted; <see langword="false"/> when none was added.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="edits"/> is <see langword="null"/>.</exception>
    public bool TryAdd(IReadOnlyList<TextEdit> edits)
    {
        ArgumentNullException.ThrowIfNull(edits);

        // The edits of one fix must be compatible with each other as well
        for (var i = 0; i < edits.Count; i++)
        {
            for (var j = i + 1; j < edits.Count; j++)
            {
                if (edits[i].ConflictsWith(edits[j]))
                {
                    return false;
                }
            }
        }

        if (edits.Any(Conflicts))
        {
            return false;
        }

        foreach (var edit in edits)
        {
            _accepted.Insert(IndexFor(edit), edit);
        }

        return true;
    }

    /// <summary>
    ///     Applies edits to a text.
    /// </summary>
    /// <param name="text">The original text. Must not be <see langword="null"/>.</param>
    /// <param name="edits">The edits, against <paramref name="text"/>, in any order. Must not be <see langword="null"/>.</param>
    /// <returns>The text with every edit applied.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when an edit has a negative start or length, starts behind the end of the text, extends behind
    ///     the end of the text (also when the sum of start and length would overflow), or when two edits conflict.
    /// </exception>
    public static string Apply(string text, IEnumerable<TextEdit> edits)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(edits);

        // Every range is checked before it is used: the end of an edit is computed from the length, which must not overflow
        var ordered = edits.ToList();
        if (ordered.Any(edit => !Fits(text, edit)))
        {
            throw new ArgumentException("An edit has a negative position or length, or lies outside the text.", nameof(edits));
        }

        // An insertion at an offset comes before a replacement that starts there
        ordered = [.. ordered.OrderBy(edit => edit.Start).ThenBy(edit => edit.Length)];
        var builder = new StringBuilder(text.Length);
        var position = 0;
        for (var i = 0; i < ordered.Count; i++)
        {
            var edit = ordered[i];
            if (edit.Start < position)
            {
                throw new ArgumentException("An edit conflicts with another edit.", nameof(edits));
            }

            if (i > 0 && edit.ConflictsWith(ordered[i - 1]))
            {
                throw new ArgumentException("Two edits conflict.", nameof(edits));
            }

            builder.Append(text, position, edit.Start - position).Append(edit.Replacement);
            position = edit.End;
        }

        return builder.Append(text, position, text.Length - position).ToString();
    }

    /// <summary>
    ///     Determines whether an edit would not change the text it is applied to.
    /// </summary>
    /// <param name="text">The text. Must not be <see langword="null"/>.</param>
    /// <param name="edit">The edit.</param>
    /// <returns><see langword="true"/> when the replaced characters already are the replacement.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="null"/>.</exception>
    public static bool IsNoOp(string text, TextEdit edit)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Fits(text, edit) && text.AsSpan(edit.Start, edit.Length).SequenceEqual(edit.Replacement);
    }

    /// <summary>
    ///     Determines whether the range of an edit lies inside a text, without computing a sum that could overflow.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="edit">The edit.</param>
    /// <returns><see langword="true"/> when the start and the length are not negative and the range ends at or before the end of the text.</returns>
    private static bool Fits(string text, TextEdit edit) =>
        edit.Start >= 0 && edit.Length >= 0 && edit.Start <= text.Length && edit.Length <= text.Length - edit.Start;

    /// <summary>
    ///     Finds the position at which an edit belongs in the sorted list of accepted edits.
    /// </summary>
    /// <param name="edit">The edit.</param>
    /// <returns>The index of the first accepted edit that is not before the edit.</returns>
    private int IndexFor(TextEdit edit)
    {
        var low = 0;
        var high = _accepted.Count;
        while (low < high)
        {
            var middle = (low + high) / 2;
            var other = _accepted[middle];
            if (other.Start < edit.Start || (other.Start == edit.Start && other.Length < edit.Length))
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    /// <summary>
    ///     Determines whether an edit conflicts with an accepted edit.
    /// </summary>
    /// <param name="edit">The edit.</param>
    /// <returns><see langword="true"/> when an accepted edit conflicts with it.</returns>
    private bool Conflicts(TextEdit edit)
    {
        // The accepted edits do not overlap, so only the neighbors of the position can conflict
        var index = IndexFor(edit);
        for (var i = Math.Max(0, index - 2); i < _accepted.Count && _accepted[i].Start <= edit.End; i++)
        {
            if (_accepted[i].ConflictsWith(edit))
            {
                return true;
            }
        }

        return false;
    }
}
