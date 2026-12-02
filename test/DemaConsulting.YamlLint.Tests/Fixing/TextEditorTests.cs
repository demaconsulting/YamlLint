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

namespace DemaConsulting.YamlLint.Tests.Fixing;

/// <summary>
///     Unit tests for <see cref="TextEditor"/>.
/// </summary>
public class TextEditorTests
{
    /// <summary>
    ///     Validates that edits that do not touch each other are all accepted and kept in text order.
    /// </summary>
    [Fact]
    public void TextEditor_TryAdd_DisjointEdits_AcceptsAllInTextOrder()
    {
        // Arrange: an editor and two fixes that edit different parts of the text
        var editor = new TextEditor();

        // Act: add the later fix first
        var first = editor.TryAdd([TextEdit.Replace(10, 12, "x")]);
        var second = editor.TryAdd([TextEdit.Replace(0, 2, "y"), TextEdit.Insert(5, "z")]);

        // Assert: both are accepted and the edits are sorted by position
        Assert.Multiple(
            () => Assert.True(first),
            () => Assert.True(second),
            () => Assert.Equal([0, 5, 10], editor.Edits.Select(edit => edit.Start)));
    }

    /// <summary>
    ///     Validates that an empty fix is accepted and adds nothing.
    /// </summary>
    [Fact]
    public void TextEditor_TryAdd_NoEdits_AcceptsAndAddsNothing()
    {
        // Arrange: an editor
        var editor = new TextEditor();

        // Act: add a fix without edits
        var accepted = editor.TryAdd([]);

        // Assert: it is accepted and the editor is still empty
        Assert.Multiple(
            () => Assert.True(accepted),
            () => Assert.Empty(editor.Edits));
    }

    /// <summary>
    ///     Validates that replacements that share characters conflict.
    /// </summary>
    [Fact]
    public void TextEditor_TryAdd_OverlappingReplacements_RejectsTheLaterFix()
    {
        // Arrange: an editor that holds the replacement of characters 0 to 5
        var editor = new TextEditor();
        editor.TryAdd([TextEdit.Replace(0, 5, "a")]);

        // Act: add a replacement of characters 3 to 8
        var accepted = editor.TryAdd([TextEdit.Replace(3, 8, "b")]);

        // Assert: it is rejected and only the first edit is kept
        Assert.Multiple(
            () => Assert.False(accepted),
            () => Assert.Single(editor.Edits));
    }

    /// <summary>
    ///     Validates that a replacement inside another replacement conflicts.
    /// </summary>
    [Fact]
    public void TextEditor_TryAdd_ReplacementInsideReplacement_Rejects()
    {
        // Arrange: an editor that holds a long replacement
        var editor = new TextEditor();
        editor.TryAdd([TextEdit.Replace(0, 10, "a")]);

        // Act: add a replacement of characters inside it
        var accepted = editor.TryAdd([TextEdit.Replace(2, 4, "b")]);

        // Assert: it is rejected
        Assert.False(accepted);
    }

    /// <summary>
    ///     Validates that a replacement that surrounds an accepted replacement conflicts.
    /// </summary>
    [Fact]
    public void TextEditor_TryAdd_ReplacementSurroundingAcceptedEdit_Rejects()
    {
        // Arrange: an editor that holds a short replacement
        var editor = new TextEditor();
        editor.TryAdd([TextEdit.Replace(2, 4, "a")]);

        // Act: add a replacement that covers it
        var accepted = editor.TryAdd([TextEdit.Replace(0, 10, "b")]);

        // Assert: it is rejected
        Assert.False(accepted);
    }

    /// <summary>
    ///     Validates that two identical replacements conflict, so that a fix is not applied twice.
    /// </summary>
    [Fact]
    public void TextEditor_TryAdd_IdenticalReplacements_Rejects()
    {
        // Arrange: an editor that holds one replacement
        var editor = new TextEditor();
        editor.TryAdd([TextEdit.Replace(2, 4, "a")]);

        // Act: add the same replacement again
        var accepted = editor.TryAdd([TextEdit.Replace(2, 4, "a")]);

        // Assert: it is rejected
        Assert.False(accepted);
    }

    /// <summary>
    ///     Validates that replacements that only touch each other do not conflict.
    /// </summary>
    [Fact]
    public void TextEditor_TryAdd_AdjacentReplacements_AcceptsBoth()
    {
        // Arrange: an editor that holds the replacement of characters 0 to 3
        var editor = new TextEditor();
        editor.TryAdd([TextEdit.Replace(0, 3, "a")]);

        // Act: add the replacement of characters 3 to 6
        var accepted = editor.TryAdd([TextEdit.Replace(3, 6, "b")]);

        // Assert: both are kept
        Assert.Multiple(
            () => Assert.True(accepted),
            () => Assert.Equal(2, editor.Edits.Count));
    }

    /// <summary>
    ///     Validates that two insertions at one offset conflict, because their order is not defined.
    /// </summary>
    [Fact]
    public void TextEditor_TryAdd_InsertionsAtSameOffset_Rejects()
    {
        // Arrange: an editor that holds an insertion at offset 4
        var editor = new TextEditor();
        editor.TryAdd([TextEdit.Insert(4, "a")]);

        // Act: add another insertion at offset 4
        var accepted = editor.TryAdd([TextEdit.Insert(4, "b")]);

        // Assert: it is rejected
        Assert.Multiple(
            () => Assert.False(accepted),
            () => Assert.Single(editor.Edits));
    }

    /// <summary>
    ///     Validates that insertions at different offsets do not conflict.
    /// </summary>
    [Fact]
    public void TextEditor_TryAdd_InsertionsAtDifferentOffsets_AcceptsBoth()
    {
        // Arrange: an editor that holds an insertion at offset 4
        var editor = new TextEditor();
        editor.TryAdd([TextEdit.Insert(4, "a")]);

        // Act: add an insertion at the next offset
        var accepted = editor.TryAdd([TextEdit.Insert(5, "b")]);

        // Assert: both are kept
        Assert.Multiple(
            () => Assert.True(accepted),
            () => Assert.Equal(2, editor.Edits.Count));
    }

    /// <summary>
    ///     Validates that an insertion at the start or at the end of a replacement does not conflict with it.
    /// </summary>
    [Fact]
    public void TextEditor_TryAdd_InsertionTouchingReplacement_AcceptsBoth()
    {
        // Arrange: an editor that holds the replacement of characters 4 to 8
        var editor = new TextEditor();
        editor.TryAdd([TextEdit.Replace(4, 8, "a")]);

        // Act: add insertions at both ends of the replacement
        var atStart = editor.TryAdd([TextEdit.Insert(4, "b")]);
        var atEnd = editor.TryAdd([TextEdit.Insert(8, "c")]);

        // Assert: both are kept, and the insertion at the start sorts before the replacement
        Assert.Multiple(
            () => Assert.True(atStart),
            () => Assert.True(atEnd),
            () => Assert.Equal(["b", "a", "c"], editor.Edits.Select(edit => edit.Replacement)));
    }

    /// <summary>
    ///     Validates that an insertion inside an accepted replacement conflicts.
    /// </summary>
    [Fact]
    public void TextEditor_TryAdd_InsertionInsideReplacement_Rejects()
    {
        // Arrange: an editor that holds the replacement of characters 4 to 8
        var editor = new TextEditor();
        editor.TryAdd([TextEdit.Replace(4, 8, "a")]);

        // Act: add an insertion at offset 6
        var accepted = editor.TryAdd([TextEdit.Insert(6, "b")]);

        // Assert: it is rejected
        Assert.False(accepted);
    }

    /// <summary>
    ///     Validates that a replacement around an accepted insertion conflicts.
    /// </summary>
    [Fact]
    public void TextEditor_TryAdd_ReplacementAroundInsertion_Rejects()
    {
        // Arrange: an editor that holds an insertion at offset 6
        var editor = new TextEditor();
        editor.TryAdd([TextEdit.Insert(6, "a")]);

        // Act: add the replacement of characters 4 to 8
        var accepted = editor.TryAdd([TextEdit.Replace(4, 8, "b")]);

        // Assert: it is rejected
        Assert.False(accepted);
    }

    /// <summary>
    ///     Validates that a fix whose own edits conflict is rejected as a whole and adds nothing.
    /// </summary>
    [Fact]
    public void TextEditor_TryAdd_EditsOfOneFixConflict_RejectsWholeFixAndAddsNothing()
    {
        // Arrange: an editor and a fix with one good edit and two that overlap
        var editor = new TextEditor();
        var fix = new List<TextEdit> { TextEdit.Replace(20, 21, "x"), TextEdit.Replace(0, 5, "a"), TextEdit.Replace(3, 8, "b") };

        // Act: add the fix
        var accepted = editor.TryAdd(fix);

        // Assert: it is rejected and not even the good edit was added
        Assert.Multiple(
            () => Assert.False(accepted),
            () => Assert.Empty(editor.Edits));
    }

    /// <summary>
    ///     Validates that a fix is added atomically: when its last edit conflicts with an accepted edit, none of its edits is added.
    /// </summary>
    [Fact]
    public void TextEditor_TryAdd_LastEditConflictsWithAccepted_AddsNoneOfTheFix()
    {
        // Arrange: an editor that holds a replacement of characters 10 to 14
        var editor = new TextEditor();
        editor.TryAdd([TextEdit.Replace(10, 14, "a")]);

        // Act: add a fix whose first edit is fine and whose second overlaps the accepted edit
        var accepted = editor.TryAdd([TextEdit.Replace(0, 2, "b"), TextEdit.Replace(12, 16, "c")]);

        // Assert: the whole fix is rejected
        Assert.Multiple(
            () => Assert.False(accepted),
            () => Assert.Single(editor.Edits));
    }

    /// <summary>
    ///     Validates that a conflict is found whichever of many accepted edits it conflicts with.
    /// </summary>
    [Fact]
    public void TextEditor_TryAdd_ManyAcceptedEdits_FindsConflictWithAnyOfThem()
    {
        // Arrange: an editor that holds ten replacements of two characters each, in scrambled order
        var editor = new TextEditor();
        foreach (var start in new[] { 40, 0, 20, 60, 10, 80, 30, 50, 70, 90 })
        {
            Assert.True(editor.TryAdd([TextEdit.Replace(start, start + 2, "x")]));
        }

        // Act: add an overlapping edit and a fitting edit
        var overlapping = editor.TryAdd([TextEdit.Replace(49, 51, "y")]);
        var fitting = editor.TryAdd([TextEdit.Replace(52, 54, "y")]);

        // Assert: only the fitting edit is accepted and the list stays sorted
        Assert.Multiple(
            () => Assert.False(overlapping),
            () => Assert.True(fitting),
            () => Assert.Equal(11, editor.Edits.Count),
            () => Assert.Equal(editor.Edits.Select(edit => edit.Start).Order(), editor.Edits.Select(edit => edit.Start)));
    }

    /// <summary>
    ///     Validates that a null list of edits is rejected.
    /// </summary>
    [Fact]
    public void TextEditor_TryAdd_NullEdits_ThrowsArgumentNullException()
    {
        // Arrange: an editor
        var editor = new TextEditor();

        // Act and assert: null is rejected
        Assert.Throws<ArgumentNullException>(() => editor.TryAdd(null!));
    }

    /// <summary>
    ///     Validates that edits are applied whatever the order in which they are given.
    /// </summary>
    [Fact]
    public void TextEditor_Apply_EditsInAnyOrder_GiveTheSameText()
    {
        // Arrange: three edits of one text, once in text order and once reversed
        const string text = "0123456789";
        var edits = new[] { TextEdit.Replace(1, 2, "A"), TextEdit.Delete(4, 6), TextEdit.Insert(8, "B") };

        // Act: apply both orders
        var ordered = TextEditor.Apply(text, edits);
        var reversed = TextEditor.Apply(text, edits.Reverse());

        // Assert: the result is the same
        Assert.Multiple(
            () => Assert.Equal("0A2367B89", ordered),
            () => Assert.Equal(ordered, reversed));
    }

    /// <summary>
    ///     Validates that no edit leaves the text as it is.
    /// </summary>
    [Fact]
    public void TextEditor_Apply_NoEdits_ReturnsTheText()
    {
        // Arrange: a text and an empty list of edits
        const string text = "a: 1\n";

        // Act: apply
        var result = TextEditor.Apply(text, []);

        // Assert: the text is unchanged
        Assert.Equal(text, result);
    }

    /// <summary>
    ///     Validates that an insertion at offset 0 goes before the first character.
    /// </summary>
    [Fact]
    public void TextEditor_Apply_InsertionAtStart_PrependsText()
    {
        // Arrange: a text and an insertion at its start
        var edits = new[] { TextEdit.Insert(0, "---\n") };

        // Act: apply
        var result = TextEditor.Apply("a: 1\n", edits);

        // Assert: the text is prepended
        Assert.Equal("---\na: 1\n", result);
    }

    /// <summary>
    ///     Validates that an insertion at the length of the text appends to it.
    /// </summary>
    [Fact]
    public void TextEditor_Apply_InsertionAtEnd_AppendsText()
    {
        // Arrange: a text and an insertion at its end
        const string text = "a: 1";
        var edits = new[] { TextEdit.Insert(text.Length, "\n") };

        // Act: apply
        var result = TextEditor.Apply(text, edits);

        // Assert: the text is appended
        Assert.Equal("a: 1\n", result);
    }

    /// <summary>
    ///     Validates that an insertion into an empty text works.
    /// </summary>
    [Fact]
    public void TextEditor_Apply_InsertionIntoEmptyText_GivesTheInsertedText()
    {
        // Arrange: an empty text and an insertion at offset 0
        var edits = new[] { TextEdit.Insert(0, "a") };

        // Act: apply
        var result = TextEditor.Apply(string.Empty, edits);

        // Assert: the text is the inserted text
        Assert.Equal("a", result);
    }

    /// <summary>
    ///     Validates that a deletion removes the characters.
    /// </summary>
    [Fact]
    public void TextEditor_Apply_Deletion_RemovesCharacters()
    {
        // Arrange: a deletion of the spaces at the end of a line
        var edits = new[] { TextEdit.Delete(4, 7) };

        // Act: apply
        var result = TextEditor.Apply("a: 1   \n", edits);

        // Assert: the spaces are gone
        Assert.Equal("a: 1\n", result);
    }

    /// <summary>
    ///     Validates that a replacement of the whole text works.
    /// </summary>
    [Fact]
    public void TextEditor_Apply_ReplacementOfWholeText_GivesReplacement()
    {
        // Arrange: an edit that covers the whole text
        const string text = "abc";
        var edits = new[] { TextEdit.Replace(0, text.Length, "xy") };

        // Act: apply
        var result = TextEditor.Apply(text, edits);

        // Assert: only the replacement is left
        Assert.Equal("xy", result);
    }

    /// <summary>
    ///     Validates that an insertion goes before a replacement that starts at the same offset and after one that ends there.
    /// </summary>
    [Fact]
    public void TextEditor_Apply_InsertionTouchingReplacement_KeepsInsertionOutsideOfReplacement()
    {
        // Arrange: a replacement of characters 2 to 4 with an insertion at each end
        var edits = new[] { TextEdit.Insert(4, "<"), TextEdit.Replace(2, 4, "R"), TextEdit.Insert(2, ">") };

        // Act: apply
        var result = TextEditor.Apply("0123456", edits);

        // Assert: the insertion at the start comes before the replacement and the one at the end after it
        Assert.Equal("01>R<456", result);
    }

    /// <summary>
    ///     Validates that adjacent replacements are applied one after the other.
    /// </summary>
    [Fact]
    public void TextEditor_Apply_AdjacentReplacements_AreBothApplied()
    {
        // Arrange: two replacements that touch
        var edits = new[] { TextEdit.Replace(0, 2, "A"), TextEdit.Replace(2, 4, "B") };

        // Act: apply
        var result = TextEditor.Apply("abcdef", edits);

        // Assert: both are applied
        Assert.Equal("ABef", result);
    }

    /// <summary>
    ///     Validates that the edits that the editor accepted can be applied.
    /// </summary>
    [Fact]
    public void TextEditor_Apply_EditsCollectedByEditor_AreApplied()
    {
        // Arrange: an editor that collected edits of two fixes
        var editor = new TextEditor();
        editor.TryAdd([TextEdit.Delete(4, 6), TextEdit.Insert(0, "#")]);
        editor.TryAdd([TextEdit.Replace(8, 9, "Z")]);

        // Act: apply the collected edits
        var result = TextEditor.Apply("0123456789", editor.Edits);

        // Assert: all edits are applied
        Assert.Equal("#012367Z9", result);
    }

    /// <summary>
    ///     Validates that edits that lie outside the text, or have a negative position or length, are rejected.
    /// </summary>
    /// <param name="start">The start of the edit.</param>
    /// <param name="length">The length of the edit.</param>
    [Theory]
    [InlineData(-1, 1)]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(4, 2)]
    [InlineData(6, 0)]
    [InlineData(7, 1)]
    [InlineData(0, 6)]
    [InlineData(5, 1)]
    [InlineData(int.MinValue, 0)]
    [InlineData(0, int.MinValue)]
    [InlineData(int.MaxValue, 0)]
    [InlineData(int.MaxValue, 1)]
    [InlineData(1, int.MaxValue)]
    [InlineData(int.MaxValue, int.MaxValue)]
    [InlineData(int.MaxValue, int.MinValue)]
    public void TextEditor_Apply_EditOutsideTheText_ThrowsArgumentException(int start, int length)
    {
        // Arrange: a text of five characters and an edit that does not fit
        var edits = new[] { new TextEdit(start, length, "x") };

        // Act and assert: the edit is rejected
        Assert.Throws<ArgumentException>(() => TextEditor.Apply("01234", edits));
    }

    /// <summary>
    ///     Validates that edits that end exactly at the boundaries of the text are accepted.
    /// </summary>
    /// <param name="start">The start of the edit.</param>
    /// <param name="length">The length of the edit.</param>
    /// <param name="expected">The expected result.</param>
    [Theory]
    [InlineData(0, 0, "-abcde")]
    [InlineData(0, 5, "-")]
    [InlineData(4, 1, "abcd-")]
    [InlineData(5, 0, "abcde-")]
    public void TextEditor_Apply_EditAtTheBoundaries_IsApplied(int start, int length, string expected)
    {
        // Arrange: a text of five characters and an edit that touches its start or its end
        var edits = new[] { new TextEdit(start, length, "-") };

        // Act: apply
        var result = TextEditor.Apply("abcde", edits);

        // Assert: the edit is applied
        Assert.Equal(expected, result);
    }
    /// <summary>
    ///     Validates that overlapping edits are rejected, whatever their order.
    /// </summary>
    [Fact]
    public void TextEditor_Apply_OverlappingEdits_ThrowsArgumentException()
    {
        // Arrange: two replacements that share a character
        var edits = new[] { TextEdit.Replace(2, 5, "a"), TextEdit.Replace(4, 6, "b") };

        // Act and assert: both orders are rejected
        Assert.Multiple(
            () => Assert.Throws<ArgumentException>(() => TextEditor.Apply("0123456789", edits)),
            () => Assert.Throws<ArgumentException>(() => TextEditor.Apply("0123456789", edits.Reverse())));
    }

    /// <summary>
    ///     Validates that two insertions at one offset are rejected.
    /// </summary>
    [Fact]
    public void TextEditor_Apply_InsertionsAtSameOffset_ThrowsArgumentException()
    {
        // Arrange: two insertions at one offset
        var edits = new[] { TextEdit.Insert(3, "a"), TextEdit.Insert(3, "b") };

        // Act and assert: the edits are rejected
        Assert.Throws<ArgumentException>(() => TextEditor.Apply("0123456789", edits));
    }

    /// <summary>
    ///     Validates that an insertion inside a replacement is rejected.
    /// </summary>
    [Fact]
    public void TextEditor_Apply_InsertionInsideReplacement_ThrowsArgumentException()
    {
        // Arrange: a replacement and an insertion in the middle of it
        var edits = new[] { TextEdit.Replace(2, 6, "a"), TextEdit.Insert(4, "b") };

        // Act and assert: the edits are rejected
        Assert.Throws<ArgumentException>(() => TextEditor.Apply("0123456789", edits));
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void TextEditor_Apply_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: no preparation is needed

        // Act and assert: a null text and null edits are rejected
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => TextEditor.Apply(null!, [])),
            () => Assert.Throws<ArgumentNullException>(() => TextEditor.Apply("a", null!)));
    }

    /// <summary>
    ///     Validates that a replacement by the same characters is a no-op.
    /// </summary>
    [Fact]
    public void TextEditor_IsNoOp_ReplacementEqualToText_ReturnsTrue()
    {
        // Arrange: an edit that replaces "b" with "b"
        var edit = TextEdit.Replace(1, 2, "b");

        // Act: ask
        var noOp = TextEditor.IsNoOp("abc", edit);

        // Assert: nothing would change
        Assert.True(noOp);
    }

    /// <summary>
    ///     Validates that an insertion of nothing is a no-op.
    /// </summary>
    [Fact]
    public void TextEditor_IsNoOp_EmptyInsertion_ReturnsTrue()
    {
        // Arrange: an insertion of the empty text
        var edit = TextEdit.Insert(2, string.Empty);

        // Act: ask
        var noOp = TextEditor.IsNoOp("abc", edit);

        // Assert: nothing would change
        Assert.True(noOp);
    }

    /// <summary>
    ///     Validates that edits that change the text are not no-ops.
    /// </summary>
    [Fact]
    public void TextEditor_IsNoOp_ChangingEdits_ReturnFalse()
    {
        // Arrange: a different replacement, an insertion, and a deletion
        var replacement = TextEdit.Replace(1, 2, "x");
        var insertion = TextEdit.Insert(1, "x");
        var deletion = TextEdit.Delete(0, 1);

        // Act and assert: none is a no-op
        Assert.Multiple(
            () => Assert.False(TextEditor.IsNoOp("abc", replacement)),
            () => Assert.False(TextEditor.IsNoOp("abc", insertion)),
            () => Assert.False(TextEditor.IsNoOp("abc", deletion)));
    }

    /// <summary>
    ///     Validates that a replacement that is longer or shorter than the replaced text is not a no-op.
    /// </summary>
    [Fact]
    public void TextEditor_IsNoOp_ReplacementOfOtherLength_ReturnsFalse()
    {
        // Arrange: an edit that replaces "ab" with "a"
        var edit = TextEdit.Replace(0, 2, "a");

        // Act: ask
        var noOp = TextEditor.IsNoOp("abc", edit);

        // Assert: the text would change
        Assert.False(noOp);
    }

    /// <summary>
    ///     Validates that an edit outside the text is not reported as a no-op.
    /// </summary>
    [Fact]
    public void TextEditor_IsNoOp_EditOutsideTheText_ReturnsFalse()
    {
        // Arrange: edits that start before the text, end behind it, have a negative length, or whose end overflows
        var negative = new TextEdit(-1, 1, "a");
        var behind = TextEdit.Replace(2, 5, "c");
        var negativeLength = new TextEdit(2, -1, string.Empty);
        var overflowing = new TextEdit(int.MaxValue, 1, "a");

        // Act and assert: none is a no-op
        Assert.Multiple(
            () => Assert.False(TextEditor.IsNoOp("abc", negative)),
            () => Assert.False(TextEditor.IsNoOp("abc", behind)),
            () => Assert.False(TextEditor.IsNoOp("abc", negativeLength)),
            () => Assert.False(TextEditor.IsNoOp("abc", overflowing)));
    }

    /// <summary>
    ///     Validates that a null text is rejected.
    /// </summary>
    [Fact]
    public void TextEditor_IsNoOp_NullText_ThrowsArgumentNullException()
    {
        // Arrange: an edit
        var edit = TextEdit.Insert(0, "a");

        // Act and assert: a null text is rejected
        Assert.Throws<ArgumentNullException>(() => TextEditor.IsNoOp(null!, edit));
    }
}
