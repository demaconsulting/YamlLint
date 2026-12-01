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
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="BlockScalarContent"/>.
/// </summary>
/// <remarks>
///     The header line of a block scalar is not content; the lines after it, up to the end of the scalar, are.
/// </remarks>
public class BlockScalarContentTests
{
    /// <summary>
    ///     Validates that the lines after a literal header up to the next key are content.
    /// </summary>
    [Fact]
    public void BlockScalarContent_Lines_LiteralScalar_ReturnsTheLinesAfterTheHeader()
    {
        // Arrange: a literal scalar of two lines followed by another key
        var document = SourceDocument.Create(Yaml.Lines("a: |", "  x", "  y", "b: 1"));

        // Act: collect the content lines
        var lines = BlockScalarContent.Lines(document);

        // Assert: the two lines after the header, and neither the header nor the next key
        Assert.Equal([2, 3], lines.Order());
    }

    /// <summary>
    ///     Validates that a folded scalar is content like a literal one.
    /// </summary>
    [Fact]
    public void BlockScalarContent_Lines_FoldedScalar_ReturnsTheLinesAfterTheHeader()
    {
        // Arrange: a folded scalar of two lines
        var document = SourceDocument.Create(Yaml.Lines("a: >", "  x", "  y", "b: 1"));

        // Act: collect the content lines
        var lines = BlockScalarContent.Lines(document);

        // Assert: lines 2 and 3
        Assert.Equal([2, 3], lines.Order());
    }

    /// <summary>
    ///     Validates that a document without a block scalar has no content lines.
    /// </summary>
    [Theory]
    [InlineData("a: 1\nb: 2\n")]
    [InlineData("a: 'x\n  y'\n")]
    [InlineData("a: x\n  y\n")]
    [InlineData("# | not a scalar\nb: 2\n")]
    [InlineData("")]
    public void BlockScalarContent_Lines_NoBlockScalar_ReturnsNothing(string text)
    {
        // Arrange: a document with no block scalar, only other multi-line forms
        var document = SourceDocument.Create(text);

        // Act: collect the content lines
        var lines = BlockScalarContent.Lines(document);

        // Assert: none
        Assert.Empty(lines);
    }

    /// <summary>
    ///     Validates that a scalar that is the last thing of a text without final line feed has its lines.
    /// </summary>
    [Fact]
    public void BlockScalarContent_Lines_ScalarAtEndOfTextWithoutLineFeed_ReturnsTheLastLine()
    {
        // Arrange: a literal scalar whose last line has no terminator
        var document = SourceDocument.Create(Yaml.LinesWithoutFinalNewline("a: |", "  x", "  y"));

        // Act: collect the content lines
        var lines = BlockScalarContent.Lines(document);

        // Assert: both lines after the header
        Assert.Equal([2, 3], lines.Order());
    }

    /// <summary>
    ///     Validates that the blank lines that a keep-chomped literal scalar owns are content.
    /// </summary>
    [Fact]
    public void BlockScalarContent_Lines_KeepChompedScalarWithTrailingBlankLines_IncludesTheBlankLines()
    {
        // Arrange: a literal scalar with "+" that keeps two blank lines at its end
        var document = SourceDocument.Create(Yaml.Lines("a: |+", "  x", string.Empty, string.Empty, "b: 1"));

        // Act: collect the content lines
        var lines = BlockScalarContent.Lines(document);

        // Assert: the text line and both blank lines belong to the scalar
        Assert.Equal([2, 3, 4], lines.Order());
    }

    /// <summary>
    ///     Validates that blank lines in the middle of a literal scalar are content.
    /// </summary>
    [Fact]
    public void BlockScalarContent_Lines_BlankLineInside_IsContent()
    {
        // Arrange: a literal scalar with a blank line between two text lines
        var document = SourceDocument.Create(Yaml.Lines("a: |", "  x", string.Empty, "  y", "b: 1"));

        // Act: collect the content lines
        var lines = BlockScalarContent.Lines(document);

        // Assert: lines 2 to 4
        Assert.Equal([2, 3, 4], lines.Order());
    }

    /// <summary>
    ///     Validates that every block scalar of a document contributes its lines, also when they are nested in
    ///     sequences and mappings.
    /// </summary>
    [Fact]
    public void BlockScalarContent_Lines_NestedAndSeveralScalars_ReturnsAllContentLines()
    {
        // Arrange: a sequence of mappings with a literal and a folded scalar, and a plain value between them
        var document = SourceDocument.Create(Yaml.Lines(
            "- a: |",
            "    x",
            "    y",
            "  b: 2",
            "- c:",
            "    d: >",
            "      z",
            "    e: 3"));

        // Act: collect the content lines
        var lines = BlockScalarContent.Lines(document);

        // Assert: the content of both scalars, and no other line
        Assert.Equal([2, 3, 7], lines.Order());
    }

    /// <summary>
    ///     Validates that a header that has a comment and an indentation indicator is not content.
    /// </summary>
    [Fact]
    public void BlockScalarContent_Lines_HeaderWithIndicatorAndComment_IsNotContent()
    {
        // Arrange: a literal scalar with an explicit indentation and a comment on the header
        var document = SourceDocument.Create(Yaml.Lines("a: |2- # note", "   x", "b: 1"));

        // Act: collect the content lines
        var lines = BlockScalarContent.Lines(document);

        // Assert: only the line after the header
        Assert.Equal([2], lines.Order());
    }

    /// <summary>
    ///     Validates that a null document is rejected.
    /// </summary>
    [Fact]
    public void BlockScalarContent_Lines_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: no document

        // Act and assert: the parameter is named
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => BlockScalarContent.Lines(null!)).ParamName);
    }

    /// <summary>
    ///     Validates that the token of a content line is the block scalar that owns the line.
    /// </summary>
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void BlockScalarContent_TokenOf_ContentLine_ReturnsTheScalar(int lineNumber)
    {
        // Arrange: a literal scalar of two lines
        var document = SourceDocument.Create(Yaml.Lines("a: |", "  x", "  y", "b: 1"));

        // Act: look up the token
        var token = BlockScalarContent.TokenOf(document, lineNumber);

        // Assert: the literal scalar whose header is on line 1
        Assert.NotNull(token);
        Assert.Equal(TokenScalarStyle.Literal, token.ScalarStyle);
        Assert.Equal(1, token.Start.Line);
    }

    /// <summary>
    ///     Validates that the lines that are not content have no token: the header, the line after the scalar,
    ///     and lines that do not exist.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(99)]
    public void BlockScalarContent_TokenOf_NotContentLine_ReturnsNull(int lineNumber)
    {
        // Arrange: a literal scalar of two lines followed by a key
        var document = SourceDocument.Create(Yaml.Lines("a: |", "  x", "  y", "b: 1"));

        // Act: look up the token
        var token = BlockScalarContent.TokenOf(document, lineNumber);

        // Assert: none
        Assert.Null(token);
    }

    /// <summary>
    ///     Validates that the token of a line in a folded scalar is a folded scalar, and that the token of a line
    ///     in a second scalar is that scalar.
    /// </summary>
    [Fact]
    public void BlockScalarContent_TokenOf_SecondScalar_ReturnsThatScalar()
    {
        // Arrange: a literal scalar followed by a folded one
        var document = SourceDocument.Create(Yaml.Lines("a: |", "  x", "b: >", "  y"));

        // Act: look up the lines of both scalars
        var first = BlockScalarContent.TokenOf(document, 2);
        var second = BlockScalarContent.TokenOf(document, 4);

        // Assert: each line belongs to its own scalar
        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.Equal(TokenScalarStyle.Literal, first.ScalarStyle);
        Assert.Equal(TokenScalarStyle.Folded, second.ScalarStyle);
    }

    /// <summary>
    ///     Validates that a trailing blank line of a keep-chomped scalar has the token of the scalar.
    /// </summary>
    [Fact]
    public void BlockScalarContent_TokenOf_TrailingBlankLineOfKeepChompedScalar_ReturnsTheScalar()
    {
        // Arrange: a literal scalar with "+" and two trailing blank lines
        var document = SourceDocument.Create(Yaml.Lines("a: |+", "  x", string.Empty, string.Empty, "b: 1"));

        // Act: look up the last blank line
        var token = BlockScalarContent.TokenOf(document, 4);

        // Assert: it belongs to the scalar
        Assert.NotNull(token);
        Assert.Equal(1, token.Start.Line);
    }

    /// <summary>
    ///     Validates that a document without a block scalar has no token for any line.
    /// </summary>
    [Fact]
    public void BlockScalarContent_TokenOf_NoBlockScalar_ReturnsNull()
    {
        // Arrange: a plain document
        var document = SourceDocument.Create(Yaml.Lines("a: 1", "b: 2"));

        // Act: look up each line
        var tokens = new[] { 1, 2 }.Select(number => BlockScalarContent.TokenOf(document, number));

        // Assert: none
        Assert.All(tokens, Assert.Null);
    }

    /// <summary>
    ///     Validates that a null document is rejected.
    /// </summary>
    [Fact]
    public void BlockScalarContent_TokenOf_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: no document

        // Act and assert: the parameter is named
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => BlockScalarContent.TokenOf(null!, 1)).ParamName);
    }
}
