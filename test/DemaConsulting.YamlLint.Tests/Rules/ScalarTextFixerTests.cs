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
///     Unit tests for <see cref="ScalarTextFixer"/>.
/// </summary>
/// <remarks>
///     The fixer tells whether the edits of a rule leave the values of the scalars as they are, so that a rule
///     keeps the style of a scalar and refuses what would change its value. The tests build the fixer for a text,
///     ask it for the scalar at an offset, and ask whether edits keep the values.
/// </remarks>
public class ScalarTextFixerTests
{
    /// <summary>
    ///     Creates the fixer for a text.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <returns>The document and its fixer.</returns>
    private static (SourceDocument Document, ScalarTextFixer Fixer) Create(string text)
    {
        var document = SourceDocument.Create(text);
        return (document, new ScalarTextFixer(document));
    }

    /// <summary>
    ///     Validates that the scalar at an offset is found when it spans lines, and only then.
    /// </summary>
    [Theory]
    [InlineData("a: |\n  x\n  y\n", 8, true)]
    [InlineData("a: |\n  x\n  y\n", 3, true)]
    [InlineData("a: x\n  y\n", 5, true)]
    [InlineData("a: \"x\n  y\"\n", 5, true)]
    [InlineData("a: x\n", 3, false)]
    [InlineData("a: \"x y\"\n", 5, false)]
    [InlineData("a: x\nb: y\n", 7, false)]
    [InlineData("a: |\n  x\n  y\nb: 1\n", 14, false)]
    public void ScalarTextFixer_ScalarAt_Offset_FindsOnlyScalarsThatSpanLines(string text, int offset, bool found)
    {
        // Arrange: a text with scalars of one line and of several lines
        var (_, fixer) = Create(text);

        // Act: look for the scalar
        var scalar = fixer.ScalarAt(offset);

        // Assert: found only inside a scalar that spans lines
        Assert.Equal(found, scalar is not null);
    }

    /// <summary>
    ///     Validates which edits keep the value of every scalar: the whitespace of a header line, of a plain scalar that
    ///     is folded, of an empty line, and of the end of a clipped or stripped block do, and the content of a block
    ///     scalar and a final line break after a clipped or kept block do not.
    /// </summary>
    [Theory]
    [InlineData("a: |  \n  x\n", 4, 6, true)]
    [InlineData("a: |2 # note\n  x\n", 4, 5, true)]
    [InlineData("a: x  \n  y\n", 4, 6, true)]
    [InlineData("a: |\n  x\n  \n  y\n", 9, 11, true)]
    [InlineData("a: |\n  x\n\n\n\nb: 1\n", 9, 11, true)]
    [InlineData("a: |-\n  x\n\n\n\nb: 1\n", 10, 12, true)]
    [InlineData("a: |-\n  x", 9, 9, true)]
    [InlineData("a: |\n  x  \nb: 1\n", 8, 10, false)]
    [InlineData("a: >\n  x  \nb: 1\n", 8, 10, false)]
    [InlineData("a: |\n  x\n\n  y\n", 9, 10, false)]
    [InlineData("a: |+\n  x\n\n\nb: 1\n", 10, 12, false)]
    [InlineData("a: |\n  x", 8, 8, false)]
    [InlineData("a: >+\n  x", 9, 9, false)]
    [InlineData("a: x\n\n\n  y\n", 5, 6, false)]
    [InlineData("a: \"x\\\t\n  y\"\n", 7, 8, false)]
    public void ScalarTextFixer_KeepsValues_Edit_ComparesTheValues(string text, int start, int end, bool expected)
    {
        // Arrange: a document and an edit that deletes a range (or, for an empty range, appends a line feed)
        var (_, fixer) = Create(text);
        var edit = start == end ? TextEdit.Insert(start, "\n") : TextEdit.Delete(start, end);

        // Act: ask whether the edit keeps the values
        var keeps = fixer.KeepsValues([edit]);

        // Assert: only the edits that keep every value are accepted
        Assert.Equal(expected, keeps);
    }

    /// <summary>
    ///     Validates that an edit that makes the text invalid never keeps the values.
    /// </summary>
    [Fact]
    public void ScalarTextFixer_KeepsValues_EditThatBreaksTheText_IsNotKept()
    {
        // Arrange: a plain scalar over two lines, and an edit that makes the text invalid
        var (_, fixer) = Create("a: x\n  y\n");

        // Act: ask whether the edit keeps the values
        var keeps = fixer.KeepsValues([TextEdit.Insert(0, "[")]);

        // Assert: a parse failure counts as a change
        Assert.False(keeps);
    }

    /// <summary>
    ///     Validates that the reasons of the refused fixes are lowercase, have no period, and tell what to do by hand.
    /// </summary>
    [Fact]
    public void ScalarTextFixer_Reasons_ExplainTheRefusalAndTheHandFix()
    {
        // Arrange: the reasons that the rules report
        string[] reasons =
        [
            ScalarTextFixer.ReasonBlockSpaces,
            ScalarTextFixer.ReasonScalarWhitespace,
            ScalarTextFixer.ReasonBlockBlankLines,
            ScalarTextFixer.ReasonScalarBlankLines,
            ScalarTextFixer.ReasonFinalBreak
        ];

        // Act and assert: each says why and what to do by hand
        Assert.All(reasons, reason =>
        {
            Assert.Contains("part of", reason, StringComparison.Ordinal);
            Assert.Contains("by hand", reason, StringComparison.Ordinal);
            Assert.False(reason.EndsWith('.'), reason);
            Assert.True(char.IsLower(reason[0]), reason);
        });
    }

    /// <summary>
    ///     Validates that a null document is rejected.
    /// </summary>
    [Fact]
    public void ScalarTextFixer_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: a document and a fixer
        var fixer = new ScalarTextFixer(SourceDocument.Create("a: x\n  y\n"));

        // Act and assert: each null argument is named
        Assert.Multiple(
            () => Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => new ScalarTextFixer(null!)).ParamName),
            () => Assert.Equal("source", Assert.Throws<ArgumentNullException>(() => fixer.KeepsValues(null!)).ParamName));
    }
}
