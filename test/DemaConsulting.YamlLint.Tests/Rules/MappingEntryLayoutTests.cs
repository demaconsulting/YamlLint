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

using DemaConsulting.YamlLint.Fixing;
using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="MappingEntryLayout"/>, <see cref="MappingLayout"/>, and <see cref="EntryLayout"/>.
/// </summary>
public class MappingEntryLayoutTests
{
    /// <summary>
    ///     Reads the layout of the first mapping of a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The document and the layout, which is not <see langword="null"/>.</returns>
    private static (SourceDocument Document, MappingLayout Layout) Read(string text)
    {
        var document = SourceDocument.Create(text);
        var mapping = MappingKeyReader.Read(document.Tokens)[0];
        var layout = MappingEntryLayout.Read(document, mapping);
        Assert.NotNull(layout);
        return (document, layout);
    }

    /// <summary>
    ///     Validates that the entries of a block mapping occupy their lines, with the terminator of the last line.
    /// </summary>
    [Fact]
    public void MappingEntryLayout_Read_BlockMapping_EntriesOccupyTheirLines()
    {
        // Arrange: two entries
        var (_, layout) = Read("a: 1\nb: 2\n");

        // Act and assert: each entry spans its line, and the second position starts after the terminator of the first
        Assert.Multiple(
            () => Assert.False(layout.IsFlow),
            () => Assert.False(layout.FirstSharesLine),
            () => Assert.Equal(new EntryLayout(0, 0, 0, 0, 4, "\n"), layout.Entries[0]),
            () => Assert.Equal(new EntryLayout(5, 5, 5, 5, 9, "\n"), layout.Entries[1]),
            () => Assert.Equal(5, layout.Entries[0].SliceEnd));
    }

    /// <summary>
    ///     Validates that the comments directly above a key are the leading comments of the entry, that a blank
    ///     line stays outside them, and that a comment that is indented deeper than the keys belongs to the entry
    ///     above it.
    /// </summary>
    [Fact]
    public void MappingEntryLayout_Read_Comments_AreAttachedToTheirEntries()
    {
        // Arrange: a blank line and a comment before the second key, and a deeper comment after the first entry
        var (_, layout) = Read("a: 1\n  # deeper\n\n# lead\nb: 2\n");

        // Act and assert: the deeper comment ends the first entry, and the lead starts after the blank line
        Assert.Multiple(
            () => Assert.Equal(15, layout.Entries[0].BodyEnd),
            () => Assert.Equal(17, layout.Entries[1].LeadStart),
            () => Assert.Equal(24, layout.Entries[1].LineStart),
            () => Assert.Equal(24, layout.Entries[1].KeyStart));
    }

    /// <summary>
    ///     Validates that the lines of a block value and the comments in it belong to the entry, and that the last
    ///     line has no terminator at the end of the text.
    /// </summary>
    [Fact]
    public void MappingEntryLayout_Read_NestedValueAndEndOfText_EntryCoversAllItsLines()
    {
        // Arrange: a nested mapping with a comment, followed by an entry without a final line break
        var (_, layout) = Read("a:\n  x: 1\n  # c\n  y: 2\nb: 3");

        // Act and assert: the first entry covers four lines, and the last has an empty terminator
        Assert.Multiple(
            () => Assert.Equal(22, layout.Entries[0].BodyEnd),
            () => Assert.Equal("\n", layout.Entries[0].Terminator),
            () => Assert.Equal(string.Empty, layout.Entries[1].Terminator),
            () => Assert.Equal(layout.Entries[1].BodyEnd, layout.Entries[1].SliceEnd));
    }

    /// <summary>
    ///     Validates that the first entry of a mapping that shares its line with the text before it is found.
    /// </summary>
    [Fact]
    public void MappingEntryLayout_Read_FirstEntryAfterAHyphen_SharesItsLine()
    {
        // Arrange: a mapping in a sequence
        var (_, layout) = Read("- a: 1\n  b: 2\n");

        // Act and assert: the key of the first entry is after the hyphen, and the line starts at the hyphen
        Assert.Multiple(
            () => Assert.True(layout.FirstSharesLine),
            () => Assert.Equal(0, layout.Entries[0].LineStart),
            () => Assert.Equal(2, layout.Entries[0].KeyStart),
            () => Assert.Equal(9, layout.Entries[1].KeyStart));
    }

    /// <summary>
    ///     Validates that the entries of a flow mapping span from the key to the end of the value.
    /// </summary>
    [Fact]
    public void MappingEntryLayout_Read_FlowMapping_EntriesSpanKeyToValueEnd()
    {
        // Arrange: a flow mapping
        var (_, layout) = Read("{a: 1, bb: [2, 3]}\n");

        // Act and assert: the commas and blanks are outside the entries
        Assert.Multiple(
            () => Assert.True(layout.IsFlow),
            () => Assert.Equal((1, 5), (layout.Entries[0].KeyStart, layout.Entries[0].BodyEnd)),
            () => Assert.Equal((7, 17), (layout.Entries[1].KeyStart, layout.Entries[1].BodyEnd)));
    }

    /// <summary>
    ///     Validates that a mapping without entries has no layout.
    /// </summary>
    [Fact]
    public void MappingEntryLayout_Read_MappingWithoutEntries_ReturnsNull()
    {
        // Arrange: an empty flow mapping
        var document = SourceDocument.Create("{}\n");
        var mapping = MappingKeyReader.Read(document.Tokens)[0];

        // Act and assert: nothing to lay out
        Assert.Null(MappingEntryLayout.Read(document, mapping));
    }

    /// <summary>
    ///     Validates that the entries are moved with their leading comments while the blank lines stay.
    /// </summary>
    [Fact]
    public void MappingEntryLayout_Reorder_BlockMapping_MovesEntriesAndKeepsBlankLines()
    {
        // Arrange: two entries with a comment and a blank line between them
        const string text = "# about b\nb: 1\n\n# about a\na: 2\n";
        var (_, layout) = Read(text);

        // Act: swap them
        var edits = MappingEntryLayout.Reorder(layout, [1, 0]);

        // Assert: the comments went with their entries, and the blank line stayed in the middle
        Assert.Equal("# about a\na: 2\n\n# about b\nb: 1\n", TextEditor.Apply(text, edits));
    }

    /// <summary>
    ///     Validates that only the positions that change are replaced, and that the order that the entries have
    ///     gives no edit.
    /// </summary>
    [Fact]
    public void MappingEntryLayout_Reorder_SameOrderOrPartOfIt_ReplacesOnlyWhatChanges()
    {
        // Arrange: three entries of which the first stays
        const string text = "a: 1\nc: 3\nb: 2\n";
        var (_, layout) = Read(text);

        // Act: keep the order, then swap the last two
        var none = MappingEntryLayout.Reorder(layout, [0, 1, 2]);
        var some = MappingEntryLayout.Reorder(layout, [0, 2, 1]);

        // Assert: no edit for the same order, and one edit from the second position for the swap
        Assert.Empty(none);
        Assert.Equal([TextEdit.Replace(5, 15, "b: 2\nc: 3\n")], some);
    }

    /// <summary>
    ///     Validates that the terminator belongs to the position, so that the end of the text without a line break
    ///     stays at the end.
    /// </summary>
    [Fact]
    public void MappingEntryLayout_Reorder_LastEntryWithoutLineBreak_KeepsTheEndOfTheText()
    {
        // Arrange: two entries, the last without a terminator
        const string text = "b: 1\r\na: 2";
        var (_, layout) = Read(text);

        // Act: swap them
        var edits = MappingEntryLayout.Reorder(layout, [1, 0]);

        // Assert: the terminators stay with the positions
        Assert.Equal("a: 2\r\nb: 1", TextEditor.Apply(text, edits));
    }

    /// <summary>
    ///     Validates that the entries of a flow mapping change places while the separators stay.
    /// </summary>
    [Fact]
    public void MappingEntryLayout_Reorder_FlowMapping_SwapsTheSpansOfTheEntries()
    {
        // Arrange: a flow mapping with a comment between the entries
        const string text = "{b: 1, # c\n a: 2}\n";
        var (_, layout) = Read(text);

        // Act: swap them
        var edits = MappingEntryLayout.Reorder(layout, [1, 0]);

        // Assert: the comma and the comment stay in place
        Assert.Equal("{a: 2, # c\n b: 1}\n", TextEditor.Apply(text, edits));
    }

    /// <summary>
    ///     Validates the removal of an entry of a block mapping, with its leading comments.
    /// </summary>
    [Fact]
    public void MappingEntryLayout_Remove_BlockEntry_RemovesItsLinesWithTheLeadingComments()
    {
        // Arrange: a commented entry in front of another entry
        const string text = "# one\na: 1\nb: 2\n";
        var (_, layout) = Read(text);

        // Act: remove the first entry
        var edit = MappingEntryLayout.Remove(layout, 0);

        // Assert: only the second entry is left
        Assert.Equal("b: 2\n", TextEditor.Apply(text, [edit!.Value]));
    }

    /// <summary>
    ///     Validates the removal of an entry of a flow mapping, with the comma after it.
    /// </summary>
    [Fact]
    public void MappingEntryLayout_Remove_FlowEntry_RemovesTheCommaAfterIt()
    {
        // Arrange: a flow mapping of three entries
        const string text = "{a: 1, b: 2, c: 3}\n";
        var (_, layout) = Read(text);

        // Act: remove the middle entry
        var edit = MappingEntryLayout.Remove(layout, 1);

        // Assert: the entry and its comma are gone
        Assert.Equal("{a: 1, c: 3}\n", TextEditor.Apply(text, [edit!.Value]));
    }

    /// <summary>
    ///     Validates that removing an entry of a flow mapping keeps the comments between it and the next entry,
    ///     while a comment inside its own value goes with the entry.
    /// </summary>
    [Theory]
    [InlineData("{a: 1, # c\n b: 2}\n", 0, "{ # c\n b: 2}\n")]
    [InlineData("{ a: 1, # c\n  b: 2}\n", 0, "{ # c\n  b: 2}\n")]
    [InlineData("{a: 1,\n # one\n # two\n b: 2}\n", 0, "{ # one\n # two\n b: 2}\n")]
    [InlineData("{a: 1, # c\r\n b: 2}\r\n", 0, "{ # c\r\n b: 2}\r\n")]
    [InlineData("{a: 1 # c\n , b: 2}\n", 0, "{ # c\n  b: 2}\n")]
    [InlineData("{a: 1, b: 2, # c\n c: 3}\n", 1, "{a: 1, # c\n c: 3}\n")]
    [InlineData("{a: [1, # inside\n 2], b: 3}\n", 0, "{b: 3}\n")]
    public void MappingEntryLayout_Remove_FlowEntryWithComments_KeepsTheCommentsBetweenEntries(string text, int index, string expected)
    {
        // Arrange: a flow mapping with comments between its entries
        var (_, layout) = Read(text);

        // Act: remove one entry
        var edit = MappingEntryLayout.Remove(layout, index);

        // Assert: the entry and its comma are gone and the comments between the entries are still there
        Assert.Equal(expected, TextEditor.Apply(text, [edit!.Value]));
    }

    /// <summary>
    ///     Validates the removal of the first entry of a mapping that shares its line, with and without a comment
    ///     in front of the next entry.
    /// </summary>
    [Theory]
    [InlineData("- a: 1\n  b: 2\n", "- b: 2\n")]
    [InlineData("- a: 1\n  # c\n  b: 2\n", "-   # c\n  b: 2\n")]
    public void MappingEntryLayout_Remove_FirstEntryThatSharesItsLine_LetsTheNextEntryTakeItsPlace(string text, string expected)
    {
        // Arrange: a mapping in a sequence
        var (_, layout) = Read(text);

        // Act: remove the first entry
        var edit = MappingEntryLayout.Remove(layout, 0);

        // Assert: the next entry follows the hyphen
        Assert.Equal(expected, TextEditor.Apply(text, [edit!.Value]));
    }

    /// <summary>
    ///     Validates that the last entry and an index outside the entries cannot be removed.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(-1)]
    public void MappingEntryLayout_Remove_LastEntryOrOutOfRange_ReturnsNull(int index)
    {
        // Arrange: a mapping of two entries
        var (_, layout) = Read("a: 1\nb: 2\n");

        // Act and assert: there is no entry after it, so no edit
        Assert.Null(MappingEntryLayout.Remove(layout, index));
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void MappingEntryLayout_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: a document, a mapping, and a layout
        var document = SourceDocument.Create("a: 1\nb: 2\n");
        var mapping = MappingKeyReader.Read(document.Tokens)[0];
        var layout = MappingEntryLayout.Read(document, mapping)!;

        // Act and assert: each null argument is named
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => MappingEntryLayout.Read(null!, mapping)).ParamName);
        Assert.Equal("mapping", Assert.Throws<ArgumentNullException>(() => MappingEntryLayout.Read(document, null!)).ParamName);
        Assert.Equal("layout", Assert.Throws<ArgumentNullException>(() => MappingEntryLayout.Reorder(null!, [0, 1])).ParamName);
        Assert.Equal("order", Assert.Throws<ArgumentNullException>(() => MappingEntryLayout.Reorder(layout, null!)).ParamName);
        Assert.Equal("layout", Assert.Throws<ArgumentNullException>(() => MappingEntryLayout.Remove(null!, 0)).ParamName);
    }
}
