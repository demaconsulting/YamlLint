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
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="FixEdits"/>.
/// </summary>
/// <remarks>
///     The tokens are taken from small documents by kind, so the edits can be compared with the offsets of the text.
/// </remarks>
public class FixEditsTests
{
    /// <summary>
    ///     Gets the first token of a kind and the token after it.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="kind">The kind of the token.</param>
    /// <returns>The token and its successor.</returns>
    private static (SourceToken Token, SourceToken Next) TokenAndNext(SourceDocument document, TokenKind kind)
    {
        var tokens = document.Tokens.Tokens;
        var index = tokens.ToList().FindIndex(t => t.Kind == kind);
        return (tokens[index], tokens[index + 1]);
    }

    /// <summary>
    ///     Validates that a marker alone on its line is removed together with its line terminator.
    /// </summary>
    [Theory]
    [InlineData("---\na: 1\n", 0, 4)]
    [InlineData("---\r\na: 1\r\n", 0, 5)]
    [InlineData("---   \na: 1\n", 0, 7)]
    [InlineData("---\t\r\na: 1\r\n", 0, 6)]
    [InlineData("a: 1\n---\nb: 2\n", 5, 9)]
    [InlineData("---", 0, 3)]
    public void FixEdits_RemoveMarker_MarkerAloneOnLine_DeletesTheWholeLine(string text, int start, int end)
    {
        // Arrange: a document whose marker is the only content of its line
        var document = SourceDocument.Create(text);
        var (marker, _) = TokenAndNext(document, TokenKind.DocumentStart);

        // Act: remove the marker
        var edit = FixEdits.RemoveMarker(document, marker);

        // Assert: the line goes with its terminator
        Assert.Equal(TextEdit.Delete(start, end), edit);
    }

    /// <summary>
    ///     Validates that a marker followed by content on its line is removed together with the blanks after it, so
    ///     that the content stays.
    /// </summary>
    [Theory]
    [InlineData("--- # comment\na: 1\n", 0, 4, "# comment\na: 1\n")]
    [InlineData("---  \t# comment\na: 1\n", 0, 6, "# comment\na: 1\n")]
    [InlineData("--- |\n  x\n", 0, 4, "|\n  x\n")]
    [InlineData("--- a\n", 0, 4, "a\n")]
    [InlineData("--- !tag a\n", 0, 4, "!tag a\n")]
    public void FixEdits_RemoveMarker_MarkerWithContentOnLine_DeletesMarkerAndBlanks(string text, int start, int end, string remaining)
    {
        // Arrange: a document whose marker shares its line with other content
        var document = SourceDocument.Create(text);
        var (marker, _) = TokenAndNext(document, TokenKind.DocumentStart);

        // Act: remove the marker
        var edit = FixEdits.RemoveMarker(document, marker);

        // Assert: only the marker and the blanks behind it go
        Assert.Equal(TextEdit.Delete(start, end), edit);
        Assert.Equal(remaining, ApplyEdits(text, edit));
    }

    /// <summary>
    ///     Validates that the end marker of a document is removed the same way as a start marker.
    /// </summary>
    [Fact]
    public void FixEdits_RemoveMarker_DocumentEndMarker_DeletesTheWholeLine()
    {
        // Arrange: a document with an end marker alone on its line
        var text = Yaml.Lines("a: 1", "...");
        var document = SourceDocument.Create(text);
        var (marker, _) = TokenAndNext(document, TokenKind.DocumentEnd);

        // Act: remove the marker
        var edit = FixEdits.RemoveMarker(document, marker);

        // Assert: the last line goes
        Assert.Equal(TextEdit.Delete(5, 9), edit);
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void FixEdits_RemoveMarker_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: a document and its marker
        var document = SourceDocument.Create("---\na: 1\n");
        var (marker, _) = TokenAndNext(document, TokenKind.DocumentStart);

        // Act and assert: each null argument is named
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => FixEdits.RemoveMarker(null!, marker)).ParamName);
        Assert.Equal("marker", Assert.Throws<ArgumentNullException>(() => FixEdits.RemoveMarker(document, null!)).ParamName);
    }

    /// <summary>
    ///     Validates that the lines deeper than the indicator lose the given amount of indentation and that the
    ///     block ends at the first line of content that is not deeper.
    /// </summary>
    [Fact]
    public void FixEdits_Reindent_DeeperLines_LoseTheAmountAndTheBlockEndsAtShallowerContent()
    {
        // Arrange: a sequence whose first item is a mapping of two lines, followed by a second item
        var text = Yaml.Lines("-   a: 1", "    b: 2", "- c: 3");
        var document = SourceDocument.Create(text);
        var (indicator, _) = TokenAndNext(document, TokenKind.BlockEntry);

        // Act: remove two spaces from the lines of the block
        var edits = FixEdits.Reindent(document, indicator, 2).ToList();

        // Assert: only the second line changes
        Assert.Equal([TextEdit.Delete(9, 11)], edits);
    }

    /// <summary>
    ///     Validates that a zero or negative amount produces no edits.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-5)]
    public void FixEdits_Reindent_AmountNotPositive_ProducesNoEdits(int amount)
    {
        // Arrange: a block with a deeper line
        var document = SourceDocument.Create(Yaml.Lines("-   a: 1", "    b: 2"));
        var (indicator, _) = TokenAndNext(document, TokenKind.BlockEntry);

        // Act: reindent
        var edits = FixEdits.Reindent(document, indicator, amount);

        // Assert: nothing to do
        Assert.Empty(edits);
    }

    /// <summary>
    ///     Validates that no more than the existing indentation is removed from a line.
    /// </summary>
    [Fact]
    public void FixEdits_Reindent_AmountLargerThanIndentation_RemovesOnlyWhatIsThere()
    {
        // Arrange: a block whose second line has two spaces of indentation, and an amount of five
        var document = SourceDocument.Create(Yaml.Lines("-    a: 1", "  b: 2"));
        var (indicator, _) = TokenAndNext(document, TokenKind.BlockEntry);

        // Act: reindent
        var edits = FixEdits.Reindent(document, indicator, 5).ToList();

        // Assert: the two spaces of the line go and not more
        Assert.Equal([TextEdit.Delete(10, 12)], edits);
    }

    /// <summary>
    ///     Validates that blank lines inside the block do not end it, and that a line of only spaces loses its
    ///     indentation like the other lines.
    /// </summary>
    [Fact]
    public void FixEdits_Reindent_BlankLinesInside_DoNotEndTheBlock()
    {
        // Arrange: an empty line and a line of three spaces between the lines of the block
        var text = Yaml.Lines("-  a: 1", string.Empty, "   ", "   b: 2", "- c: 3");
        var document = SourceDocument.Create(text);
        var (indicator, _) = TokenAndNext(document, TokenKind.BlockEntry);

        // Act: remove one space
        var edits = FixEdits.Reindent(document, indicator, 1).ToList();

        // Assert: the whitespace-only line and the following line lose one space; the empty line has none to lose
        Assert.Equal([TextEdit.Delete(9, 10), TextEdit.Delete(13, 14)], edits);
    }

    /// <summary>
    ///     Validates that the block of a nested indicator ends at the first line that is not deeper than the
    ///     indicator itself, not than the start of the line.
    /// </summary>
    [Fact]
    public void FixEdits_Reindent_NestedIndicator_StopsAtLineAsShallowAsTheIndicator()
    {
        // Arrange: a nested sequence of two items, the first of which has two lines, and a key after it
        var text = Yaml.Lines("k:", "  -   a: 1", "      b: 2", "  - c: 3", "z: 1");
        var document = SourceDocument.Create(text);
        var (indicator, _) = TokenAndNext(document, TokenKind.BlockEntry);

        // Act: remove two spaces
        var edits = FixEdits.Reindent(document, indicator, 2).ToList();

        // Assert: only the line between the indicator and the next item changes
        Assert.Equal([TextEdit.Delete(14, 16)], edits);
    }

    /// <summary>
    ///     Validates that the block can run to the end of the document.
    /// </summary>
    [Fact]
    public void FixEdits_Reindent_BlockToEndOfDocument_CoversTheLastLine()
    {
        // Arrange: a block whose last line has no terminator
        var text = Yaml.LinesWithoutFinalNewline("-   a: 1", "    b: 2", "    c: 3");
        var document = SourceDocument.Create(text);
        var (indicator, _) = TokenAndNext(document, TokenKind.BlockEntry);

        // Act: remove three spaces
        var edits = FixEdits.Reindent(document, indicator, 3).ToList();

        // Assert: both following lines change
        Assert.Equal([TextEdit.Delete(9, 12), TextEdit.Delete(18, 21)], edits);
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void FixEdits_Reindent_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: a document and an indicator
        var document = SourceDocument.Create("- a\n");
        var (indicator, _) = TokenAndNext(document, TokenKind.BlockEntry);

        // Act and assert: each null argument is named
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => FixEdits.Reindent(null!, indicator, 1)).ParamName);
        Assert.Equal("indicator", Assert.Throws<ArgumentNullException>(() => FixEdits.Reindent(document, null!, 1)).ParamName);
    }

    /// <summary>
    ///     Validates that a fix with a gap that shrinks and a block collection behind the indicator also gets the
    ///     edits that reindent the block.
    /// </summary>
    [Theory]
    [InlineData("-   a: 1\n    b: 2\n", "- a: 1\n  b: 2\n")]
    [InlineData("-   - a\n    - b\n", "- - a\n  - b\n")]
    public void FixEdits_WithReindent_ShrinkingGapBeforeBlock_AddsTheReindentEdits(string text, string expected)
    {
        // Arrange: a hyphen with three spaces and a block behind it; the fix replaces the gap by one space
        var document = SourceDocument.Create(text);
        var (indicator, next) = TokenAndNext(document, TokenKind.BlockEntry);
        var fix = RuleFix.Of(new RuleFinding(1, 2, "gap"), TextEdit.Replace(1, 4, " "));

        // Act: add the reindent edits
        var result = FixEdits.WithReindent(fix, document, indicator, next);

        // Assert: the gap edit comes first, the reindent edits follow, and the text is fixed
        Assert.Equal(fix.Finding, result.Finding);
        Assert.Equal(fix.Edits[0], result.Edits[0]);
        Assert.True(result.Edits.Count > 1);
        Assert.Equal(expected, ApplyEdits(text, [.. result.Edits]));
    }

    /// <summary>
    ///     Validates that a fix whose gap does not shrink is returned as it is.
    /// </summary>
    [Fact]
    public void FixEdits_WithReindent_GrowingGap_ReturnsTheFixUnchanged()
    {
        // Arrange: a hyphen with one space that a fix would widen to three
        var document = SourceDocument.Create(Yaml.Lines("- a: 1", "  b: 2"));
        var (indicator, next) = TokenAndNext(document, TokenKind.BlockEntry);
        var fix = RuleFix.Of(new RuleFinding(1, 2, "gap"), TextEdit.Replace(1, 2, "   "));

        // Act: add the reindent edits
        var result = FixEdits.WithReindent(fix, document, indicator, next);

        // Assert: the same fix
        Assert.Equal(fix, result);
    }

    /// <summary>
    ///     Validates that a fix whose gap keeps its size is returned as it is.
    /// </summary>
    [Fact]
    public void FixEdits_WithReindent_SameSizeGap_ReturnsTheFixUnchanged()
    {
        // Arrange: a fix that replaces one space by one space
        var document = SourceDocument.Create(Yaml.Lines("- a: 1", "  b: 2"));
        var (indicator, next) = TokenAndNext(document, TokenKind.BlockEntry);
        var fix = RuleFix.Of(new RuleFinding(1, 2, "gap"), TextEdit.Replace(1, 2, " "));

        // Act: add the reindent edits
        var result = FixEdits.WithReindent(fix, document, indicator, next);

        // Assert: the same fix
        Assert.Equal(fix, result);
    }

    /// <summary>
    ///     Validates that a fix that cannot be applied is returned as it is.
    /// </summary>
    [Fact]
    public void FixEdits_WithReindent_UnfixableFix_ReturnsTheFixUnchanged()
    {
        // Arrange: a finding without edits
        var document = SourceDocument.Create(Yaml.Lines("-   a: 1", "    b: 2"));
        var (indicator, next) = TokenAndNext(document, TokenKind.BlockEntry);
        var fix = RuleFix.Unfixable(new RuleFinding(1, 2, "gap"));

        // Act: add the reindent edits
        var result = FixEdits.WithReindent(fix, document, indicator, next);

        // Assert: still without edits
        Assert.False(result.IsFixable);
        Assert.Equal(fix, result);
    }

    /// <summary>
    ///     Validates that a fix is returned as it is when what follows the indicator is not a block collection.
    /// </summary>
    [Theory]
    [InlineData("-   a\n")]
    [InlineData("-   [a, b]\n")]
    [InlineData("-   {a: 1}\n")]
    public void FixEdits_WithReindent_NextIsNotBlockCollection_ReturnsTheFixUnchanged(string text)
    {
        // Arrange: a hyphen with a scalar or a flow collection behind it
        var document = SourceDocument.Create(text);
        var (indicator, next) = TokenAndNext(document, TokenKind.BlockEntry);
        var fix = RuleFix.Of(new RuleFinding(1, 2, "gap"), TextEdit.Replace(1, 4, " "));

        // Act: add the reindent edits
        var result = FixEdits.WithReindent(fix, document, indicator, next);

        // Assert: the same fix
        Assert.Equal(fix, result);
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void FixEdits_WithReindent_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: a document and two tokens
        var document = SourceDocument.Create("-   a: 1\n");
        var (indicator, next) = TokenAndNext(document, TokenKind.BlockEntry);
        var fix = RuleFix.Of(new RuleFinding(1, 2, "gap"), TextEdit.Replace(1, 4, " "));

        // Act and assert: each null argument is named
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => FixEdits.WithReindent(fix, null!, indicator, next)).ParamName);
        Assert.Equal("indicator", Assert.Throws<ArgumentNullException>(() => FixEdits.WithReindent(fix, document, null!, next)).ParamName);
        Assert.Equal("next", Assert.Throws<ArgumentNullException>(() => FixEdits.WithReindent(fix, document, indicator, null!)).ParamName);
    }

    /// <summary>
    ///     Applies edits to a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="edits">The edits.</param>
    /// <returns>The edited text.</returns>
    private static string ApplyEdits(string text, params TextEdit[] edits) =>
        TextEditor.Apply(text, edits);
}
