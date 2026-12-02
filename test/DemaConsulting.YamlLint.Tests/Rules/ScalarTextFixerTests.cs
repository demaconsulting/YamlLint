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
///     The fixer keeps the edits of a rule when they leave the values of the scalars as they are, and otherwise
///     rewrites the scalar. The tests build the fixer for a text, ask it for the scalar at an offset, and apply the
///     edits that it gives.
/// </remarks>
public class ScalarTextFixerTests
{
    /// <summary>
    ///     Creates the fixer for a text.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="maxLineLength">The limit for the length of a line that the context gives.</param>
    /// <returns>The document and its fixer.</returns>
    private static (SourceDocument Document, ScalarTextFixer Fixer) Create(string text, int maxLineLength = FixContext.Unlimited)
    {
        var document = SourceDocument.Create(text);
        return (document, new ScalarTextFixer(document, new FixContext("\n", maxLineLength)));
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
    ///     Validates that edits that keep the value of every scalar are given back as they are.
    /// </summary>
    [Fact]
    public void ScalarTextFixer_Fix_EditsThatKeepTheValue_AreReturned()
    {
        // Arrange: a plain scalar over two lines, and an edit that deletes spaces that are not part of its value
        var (document, fixer) = Create("a: x  \n  y\n");
        var scalar = fixer.ScalarAt(5)!;
        IReadOnlyList<TextEdit> edits = [TextEdit.Delete(4, 6)];

        // Act: ask for the fix
        var fix = fixer.Fix(scalar, edits);

        // Assert: the edits of the rule are kept
        Assert.Same(edits, fix);
        Assert.Equal("a: x\n  y\n", TextEditor.Apply(document.Text, fix));
    }

    /// <summary>
    ///     Validates that edits that change the value are replaced by the rewrite of the scalar.
    /// </summary>
    [Fact]
    public void ScalarTextFixer_Fix_EditsThatChangeTheValue_AreReplacedByARewrite()
    {
        // Arrange: a literal scalar and an edit that deletes spaces that are part of its value
        var (document, fixer) = Create("a: |\n  x  \nb: 1\n");
        var scalar = fixer.ScalarAt(8)!;

        // Act: ask for the fix
        var fix = fixer.Fix(scalar, [TextEdit.Delete(8, 10)]);

        // Assert: the scalar is written with escapes, and the value is the same
        Assert.Equal("a: \"x  \\n\"\nb: 1\n", TextEditor.Apply(document.Text, fix));
    }

    /// <summary>
    ///     Validates that the text to append goes with the last edit of the rewrite, and not with an edit that is kept.
    /// </summary>
    [Fact]
    public void ScalarTextFixer_Fix_Appended_FollowsTheRewriteOnly()
    {
        // Arrange: a literal scalar at the end of the text, and an edit that appends a line feed
        var (document, fixer) = Create("a: |\n  x");
        var scalar = fixer.ScalarAt(7)!;
        IReadOnlyList<TextEdit> append = [TextEdit.Insert(8, "\n")];

        // Act: ask for the fix
        var fix = fixer.Fix(scalar, append, "\n");

        // Assert: the rewrite ends with the line feed
        Assert.Equal("a: \"x\"\n", TextEditor.Apply(document.Text, fix));
    }

    /// <summary>
    ///     Validates that the rewrite is planned once per scalar: two calls give the same edits.
    /// </summary>
    [Fact]
    public void ScalarTextFixer_Fix_SameScalarTwice_GivesTheSameRewrite()
    {
        // Arrange: a literal scalar and two edits that change its value
        var (_, fixer) = Create("a: |\n  x  \n  y  \n");
        var scalar = fixer.ScalarAt(8)!;

        // Act: ask twice
        var first = fixer.Fix(scalar, [TextEdit.Delete(8, 10)]);
        var second = fixer.Fix(scalar, [TextEdit.Delete(14, 16)]);

        // Assert: the same rewrite
        Assert.Equal(first, second);
    }

    /// <summary>
    ///     Validates that the lines of the rewrite stay within the limit of the context.
    /// </summary>
    [Fact]
    public void ScalarTextFixer_Fix_LineLimitOfTheContext_LimitsTheRewrite()
    {
        // Arrange: a literal scalar with a long line, and a limit of 20
        var (document, fixer) = Create("a: |\n  aaa bbb ccc ddd eee fff ggg  \n", 20);
        var scalar = fixer.ScalarAt(8)!;

        // Act: ask for the fix of the trailing spaces
        var fix = fixer.Fix(scalar, [TextEdit.Delete(33, 35)]);

        // Assert: no line is longer than the limit
        Assert.All(TextEditor.Apply(document.Text, fix).Split('\n'), line => Assert.True(line.Length <= 20, line));
    }

    /// <summary>
    ///     Validates that a text that does not parse never keeps the edits and gives no rewrite for a scalar it cannot read.
    /// </summary>
    [Fact]
    public void ScalarTextFixer_Fix_EditThatBreaksTheText_IsNotKept()
    {
        // Arrange: a plain scalar over two lines, and an edit that makes the text invalid
        var (_, fixer) = Create("a: x\n  y\n");
        var scalar = fixer.ScalarAt(5)!;
        IReadOnlyList<TextEdit> edits = [TextEdit.Insert(0, "[")];

        // Act: ask for the fix
        var fix = fixer.Fix(scalar, edits);

        // Assert: the edit is not what is given back
        Assert.NotSame(edits, fix);
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void ScalarTextFixer_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: a document, a context, a scalar, and edits
        var document = SourceDocument.Create("a: x\n  y\n");
        var scalar = new ScalarTextFixer(document, FixContext.Default).ScalarAt(5)!;
        var fixer = new ScalarTextFixer(document, FixContext.Default);

        // Act and assert: each null argument is named
        Assert.Multiple(
            () => Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => new ScalarTextFixer(null!, FixContext.Default)).ParamName),
            () => Assert.Equal("context", Assert.Throws<ArgumentNullException>(() => new ScalarTextFixer(document, null!)).ParamName),
            () => Assert.Equal("scalar", Assert.Throws<ArgumentNullException>(() => fixer.Fix(null!, [])).ParamName),
            () => Assert.Equal("edits", Assert.Throws<ArgumentNullException>(() => fixer.Fix(scalar, null!)).ParamName));
    }
}
