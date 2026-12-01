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
///     One line of a source document: its text, its terminator, and its length in characters.
/// </summary>
/// <remarks>
///     The text excludes the line terminator so that rules can reason about content and terminators
///     independently (trailing spaces, line length, and line-ending style are separate rules). The length
///     counts Unicode code points rather than UTF-16 units, as yamllint does, so that a character outside
///     the Basic Multilingual Plane counts once. Instances are immutable and safe for concurrent use.
/// </remarks>
internal sealed class SourceLine
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="SourceLine"/> class.
    /// </summary>
    /// <param name="number">The 1-based line number.</param>
    /// <param name="text">The text of the line without its terminator. Must not be <see langword="null"/>.</param>
    /// <param name="terminator">The terminator: <c>"\n"</c>, <c>"\r\n"</c>, or the empty string for a last line without one.</param>
    /// <param name="startIndex">The 0-based UTF-16 offset of the first character of the line in the document text.</param>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="text"/> or <paramref name="terminator"/> is <see langword="null"/>.
    /// </exception>
    public SourceLine(int number, string text, string terminator, int startIndex = 0)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(terminator);
        Number = number;
        StartIndex = startIndex;
        Text = text;
        Terminator = terminator;
        Length = CountCodePoints(text);
    }

    /// <summary>
    ///     Gets the 1-based line number.
    /// </summary>
    public int Number { get; }

    /// <summary>
    ///     Gets the 0-based UTF-16 offset of the first character of the line in the text of the document.
    /// </summary>
    public int StartIndex { get; }

    /// <summary>
    ///     Gets the text of the line without its terminator.
    /// </summary>
    public string Text { get; }

    /// <summary>
    ///     Gets the terminator of the line: <c>"\n"</c>, <c>"\r\n"</c>, or the empty string when the last
    ///     line of the document has no terminator.
    /// </summary>
    public string Terminator { get; }

    /// <summary>
    ///     Gets the length of <see cref="Text"/> in Unicode code points.
    /// </summary>
    public int Length { get; }

    /// <summary>
    ///     Gets the 1-based column, counted in Unicode code points, of a position in <see cref="Text"/>.
    /// </summary>
    /// <param name="index">
    ///     The 0-based UTF-16 index into <see cref="Text"/>; <c>Text.Length</c> is allowed and gives the column
    ///     just after the last character.
    /// </param>
    /// <returns>The column: the number of code points before the index, plus one.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="index"/> is negative or greater than the length of <see cref="Text"/>.</exception>
    public int ColumnOf(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Text.Length);

        // A line whose length in code points equals its length in UTF-16 units has no surrogate pairs
        return (Length == Text.Length ? index : CountCodePoints(Text[..index])) + 1;
    }

    /// <summary>
    ///     Counts the Unicode code points of a text, counting a valid surrogate pair once.
    /// </summary>
    /// <param name="text">The text to measure.</param>
    /// <returns>The number of code points; an unpaired surrogate counts as one.</returns>
    private static int CountCodePoints(string text)
    {
        // A low surrogate that follows a high surrogate completes a pair and adds no further code point
        var count = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (!(char.IsLowSurrogate(text[i]) && i > 0 && char.IsHighSurrogate(text[i - 1])))
            {
                count++;
            }
        }

        return count;
    }
}
