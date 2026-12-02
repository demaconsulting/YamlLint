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

using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="TextEdit"/>.
/// </summary>
/// <remarks>
///     The conflict tests are written as a truth table of two edits, each given by start and length, and checked in
///     both directions because the relation has to be symmetric.
/// </remarks>
public class TextEditTests
{
    /// <summary>
    ///     Validates that the constructor keeps its three values.
    /// </summary>
    [Fact]
    public void TextEdit_Constructor_Values_AreKept()
    {
        // Arrange: the values of an edit

        // Act: create the edit
        var edit = new TextEdit(4, 3, "xy");

        // Assert: the values are exposed unchanged
        Assert.Equal(4, edit.Start);
        Assert.Equal(3, edit.Length);
        Assert.Equal("xy", edit.Replacement);
    }

    /// <summary>
    ///     Validates that the end of an edit is its start plus its length.
    /// </summary>
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(5, 0, 5)]
    [InlineData(0, 4, 4)]
    [InlineData(7, 3, 10)]
    public void TextEdit_End_StartAndLength_IsTheSum(int start, int length, int expected)
    {
        // Arrange: an edit of the given range
        var edit = new TextEdit(start, length, string.Empty);

        // Act: read the end
        var end = edit.End;

        // Assert: start plus length
        Assert.Equal(expected, end);
    }

    /// <summary>
    ///     Validates that an insertion has no length and the given text at the given offset.
    /// </summary>
    [Fact]
    public void TextEdit_Insert_OffsetAndText_IsEmptyRangeWithTheText()
    {
        // Arrange: an offset and a text

        // Act: create the insertion
        var edit = TextEdit.Insert(6, "abc");

        // Assert: it has no length, so its end is its start
        Assert.Equal(new TextEdit(6, 0, "abc"), edit);
        Assert.Equal(6, edit.End);
    }

    /// <summary>
    ///     Validates that a deletion covers the range from its start up to, not including, its end and has no
    ///     replacement.
    /// </summary>
    [Fact]
    public void TextEdit_Delete_Range_IsRangeWithEmptyReplacement()
    {
        // Arrange: the range from offset 2 up to offset 9

        // Act: create the deletion
        var edit = TextEdit.Delete(2, 9);

        // Assert: seven characters from offset 2, replaced by nothing
        Assert.Equal(new TextEdit(2, 7, string.Empty), edit);
        Assert.Equal(9, edit.End);
    }

    /// <summary>
    ///     Validates that a deletion of an empty range is an edit with no length.
    /// </summary>
    [Fact]
    public void TextEdit_Delete_EmptyRange_HasNoLength()
    {
        // Arrange: a range whose start equals its end

        // Act: create the deletion
        var edit = TextEdit.Delete(3, 3);

        // Assert: nothing is deleted
        Assert.Equal(0, edit.Length);
    }

    /// <summary>
    ///     Validates that a replacement covers its range and carries the new text.
    /// </summary>
    [Fact]
    public void TextEdit_Replace_Range_IsRangeWithTheText()
    {
        // Arrange: the range from offset 1 up to offset 4

        // Act: create the replacement
        var edit = TextEdit.Replace(1, 4, "zz");

        // Assert: three characters from offset 1, replaced by the text
        Assert.Equal(new TextEdit(1, 3, "zz"), edit);
        Assert.Equal(4, edit.End);
    }

    /// <summary>
    ///     Validates the truth table of the conflict relation: overlapping replacements conflict, touching ones do
    ///     not; insertions conflict with each other only at the same offset, and with a replacement only when they
    ///     are strictly inside of it.
    /// </summary>
    [Theory]
    // Two replacements: disjoint, touching, overlapping, contained, equal
    [InlineData(0, 2, 5, 2, false)]
    [InlineData(0, 2, 2, 2, false)]
    [InlineData(0, 3, 2, 3, true)]
    [InlineData(0, 6, 2, 2, true)]
    [InlineData(3, 4, 3, 4, true)]
    [InlineData(3, 1, 3, 4, true)]
    [InlineData(3, 4, 6, 4, true)]
    [InlineData(3, 3, 6, 4, false)]
    // Two insertions: only the same offset conflicts
    [InlineData(4, 0, 4, 0, true)]
    [InlineData(4, 0, 5, 0, false)]
    [InlineData(5, 0, 4, 0, false)]
    // An insertion and a replacement: strictly inside conflicts, at either border does not
    [InlineData(5, 0, 3, 5, true)]
    [InlineData(3, 0, 3, 5, false)]
    [InlineData(8, 0, 3, 5, false)]
    [InlineData(2, 0, 3, 5, false)]
    [InlineData(9, 0, 3, 5, false)]
    [InlineData(4, 0, 3, 5, true)]
    [InlineData(7, 0, 3, 5, true)]
    public void TextEdit_ConflictsWith_TruthTable_MatchesTheDefinition(int startA, int lengthA, int startB, int lengthB, bool expected)
    {
        // Arrange: two edits with the given ranges
        var first = new TextEdit(startA, lengthA, "a");
        var second = new TextEdit(startB, lengthB, "b");

        // Act: ask both directions
        var forward = first.ConflictsWith(second);
        var backward = second.ConflictsWith(first);

        // Assert: the expected answer, the same in both directions
        Assert.Equal(expected, forward);
        Assert.Equal(expected, backward);
    }

    /// <summary>
    ///     Validates that an edit that is empty (an insertion of nothing) at an offset still conflicts with another
    ///     insertion at the same offset, because the order of two insertions is not defined.
    /// </summary>
    [Fact]
    public void TextEdit_ConflictsWith_TwoInsertionsAtOneOffset_ConflictsWhateverTheTexts()
    {
        // Arrange: two insertions of different texts at the same offset
        var first = TextEdit.Insert(2, "x");
        var second = TextEdit.Insert(2, string.Empty);

        // Act and assert: they conflict
        Assert.True(first.ConflictsWith(second));
    }

    /// <summary>
    ///     Validates that an edit conflicts with itself.
    /// </summary>
    [Fact]
    public void TextEdit_ConflictsWith_SameEdit_Conflicts()
    {
        // Arrange: a replacement
        var edit = TextEdit.Replace(2, 5, "q");

        // Act and assert: it conflicts with a copy of itself
        Assert.True(edit.ConflictsWith(edit));
    }
}
