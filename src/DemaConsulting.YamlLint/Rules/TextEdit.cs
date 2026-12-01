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
///     One change to the text of a document: the characters from <see cref="Start"/> for <see cref="Length"/>
///     characters are replaced by <see cref="Replacement"/>.
/// </summary>
/// <remarks>
///     An edit always refers to the text that the rule checked, never to a text that other edits have already
///     changed, so the fixes of one pass can be collected independently and applied together. A zero length
///     makes the edit an insertion, an empty replacement makes it a deletion. The offsets are UTF-16 offsets
///     into <c>SourceDocument.Text</c>, like <c>SourcePosition.Index</c>. An edit is an immutable value and is
///     safe for concurrent use.
/// </remarks>
/// <param name="Start">The 0-based offset of the first replaced character; <c>Text.Length</c> is allowed for an insertion at the end.</param>
/// <param name="Length">The number of replaced characters; zero for an insertion.</param>
/// <param name="Replacement">The text that takes the place of the replaced characters; may be empty.</param>
internal readonly record struct TextEdit(int Start, int Length, string Replacement)
{
    /// <summary>
    ///     Gets the offset after the last replaced character.
    /// </summary>
    public int End => Start + Length;

    /// <summary>
    ///     Creates an edit that inserts a text.
    /// </summary>
    /// <param name="index">The offset of the insertion.</param>
    /// <param name="text">The inserted text.</param>
    /// <returns>The edit.</returns>
    public static TextEdit Insert(int index, string text) => new(index, 0, text);

    /// <summary>
    ///     Creates an edit that deletes a range of the text.
    /// </summary>
    /// <param name="start">The offset of the first deleted character.</param>
    /// <param name="end">The offset after the last deleted character.</param>
    /// <returns>The edit.</returns>
    public static TextEdit Delete(int start, int end) => new(start, end - start, string.Empty);

    /// <summary>
    ///     Creates an edit that replaces a range of the text.
    /// </summary>
    /// <param name="start">The offset of the first replaced character.</param>
    /// <param name="end">The offset after the last replaced character.</param>
    /// <param name="text">The replacement.</param>
    /// <returns>The edit.</returns>
    public static TextEdit Replace(int start, int end, string text) => new(start, end - start, text);

    /// <summary>
    ///     Determines whether two edits cannot be applied together because their ranges intersect, or because
    ///     they insert at the same offset and the order of the insertions would be arbitrary.
    /// </summary>
    /// <param name="other">The other edit.</param>
    /// <returns><see langword="true"/> when the edits conflict; otherwise <see langword="false"/>.</returns>
    public bool ConflictsWith(TextEdit other)
    {
        // Two insertions at one offset have no defined order
        if (Length == 0 && other.Length == 0)
        {
            return Start == other.Start;
        }

        // An insertion conflicts only with a replacement that surrounds it, not with one that touches it
        if (Length == 0)
        {
            return Start > other.Start && Start < other.End;
        }

        if (other.Length == 0)
        {
            return other.Start > Start && other.Start < End;
        }

        return Start < other.End && other.Start < End;
    }
}
