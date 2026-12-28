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
using SharpYaml;
using SharpYaml.Events;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="FoldedScalarWriter"/>.
/// </summary>
/// <remarks>
///     The values follow the edge cases of the long-line experiment for issue 21: paragraphs, more-indented lines, a
///     leading space or tab, trailing and leading line feeds, characters that a folded block cannot hold, white space
///     at the end of a line, and a word that is longer than the limit.
/// </remarks>
public class FoldedScalarWriterTests
{
    /// <summary>
    ///     A sentence of 106 characters that is too long for a limit of 100 behind an indent of 4.
    /// </summary>
    private const string Sentence =
        "the quick brown fox jumps over the lazy dog and keeps running past the end of the line limit of the linter";

    /// <summary>
    ///     Writes a value with an indent of 4, an indicator of 2, a limit of 120, no accepted long line, and at most two
    ///     blank lines in a row.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The result of the writer.</returns>
    private static FoldedScalar Write(string value) => FoldedScalarWriter.Write(value, 4, 2, 120, _ => false, 2);

    /// <summary>
    ///     Reads the value of the only scalar of a mapping entry whose value is a folded block.
    /// </summary>
    /// <param name="folded">The folded block.</param>
    /// <returns>The value that SharpYaml reads.</returns>
    private static string ReadBack(FoldedScalar folded)
    {
        var text = "key: " + folded.Header + "\n" + string.Concat(folded.Lines.Select(line => (line.Length == 0 ? string.Empty : "  " + line) + "\n"));
        using var reader = new StringReader(text);
        var parser = Parser.CreateParser(reader);
        var values = new List<string>();
        while (parser.MoveNext())
        {
            if (parser.Current is Scalar scalar)
            {
                values.Add(scalar.Value);
            }
        }

        return values[1];
    }

    /// <summary>
    ///     Validates that each line feed between two lines of text is written as one blank line, that a long line of
    ///     text is broken at a single space, and that a value without a final line feed is stripped.
    /// </summary>
    [Fact]
    public void FoldedScalarWriter_Write_Paragraphs_WriteOneBlankLinePerLineFeed()
    {
        // Arrange: two lines of text, a blank line, and a paragraph that is too long for 120 behind an indent of 4
        var value = Sentence + "\n" + Sentence + "\n\nnext paragraph " + Sentence;

        // Act: write
        var folded = Write(value);

        // Assert: the header strips, one blank line per line feed, and the long line is broken
        Assert.Null(folded.Reason);
        Assert.Equal(">-", folded.Header);
        Assert.Equal(
            [Sentence, string.Empty, Sentence, string.Empty, string.Empty, "next paragraph " + Sentence[..^7], "linter"],
            folded.Lines);
    }

    /// <summary>
    ///     Validates that a line feed next to a more-indented line is written with one blank line fewer, because the
    ///     line break next to such a line is kept.
    /// </summary>
    [Theory]
    [InlineData("for x in a b; do\n  echo one\ndone\n", new[] { "for x in a b; do", "  echo one", "done" })]
    [InlineData("if x; then\n  echo one\n\n  echo two\nfi\n", new[] { "if x; then", "  echo one", "", "  echo two", "fi" })]
    public void FoldedScalarWriter_Write_MoreIndentedLines_UseOneBlankLineFewer(string value, string[] expected)
    {
        // Arrange: a script with more-indented lines

        // Act: write
        var folded = Write(value);

        // Assert: clip chomping, and the lines without extra blank lines around the more-indented ones
        Assert.Equal(">", folded.Header);
        Assert.Equal(expected, folded.Lines);
    }

    /// <summary>
    ///     Validates that an indentation indicator is written when the first line of text starts with a space or a
    ///     tab, because the indentation of the block could not be read otherwise.
    /// </summary>
    [Theory]
    [InlineData("  lead line\nsecond")]
    [InlineData("\tTabbed first line\nsecond")]
    [InlineData("\n  lead after a blank line")]
    public void FoldedScalarWriter_Write_FirstLineStartsWithWhiteSpace_AddsIndentationIndicator(string value)
    {
        // Arrange: a value whose first line of text starts with white space

        // Act: write
        var folded = Write(value);

        // Assert: the indicator of 2 and strip chomping
        Assert.Equal(">2-", folded.Header);
        Assert.Equal(value, ReadBack(folded));
    }

    /// <summary>
    ///     Validates that the number of trailing line feeds chooses the chomping, with the extra line feeds of a kept
    ///     value as blank lines.
    /// </summary>
    [Theory]
    [InlineData("a\nb", ">-", new[] { "a", "", "b" })]
    [InlineData("a\nb\n", ">", new[] { "a", "", "b" })]
    [InlineData("a\nb\n\n\n", ">+", new[] { "a", "", "b", "", "" })]
    public void FoldedScalarWriter_Write_TrailingLineFeeds_ChooseChomping(string value, string header, string[] lines)
    {
        // Arrange: a value with zero, one, or three trailing line feeds

        // Act: write
        var folded = Write(value);

        // Assert: the chomping and the lines
        Assert.Equal(header, folded.Header);
        Assert.Equal(lines, folded.Lines);
    }

    /// <summary>
    ///     Validates that leading line feeds are written as blank lines.
    /// </summary>
    [Fact]
    public void FoldedScalarWriter_Write_LeadingLineFeeds_AreBlankLines()
    {
        // Arrange: two line feeds before the text

        // Act: write
        var folded = Write("\n\n" + Sentence);

        // Assert: two blank lines and the text
        Assert.Equal(">-", folded.Header);
        Assert.Equal([string.Empty, string.Empty, Sentence], folded.Lines);
    }

    /// <summary>
    ///     Validates that a character that is not printable in YAML, an unpaired surrogate, a byte order mark, and the
    ///     characters that YAML 1.1 reads as line breaks are refused, although a parser may accept some of them.
    /// </summary>
    [Theory]
    [InlineData(0x0007)]
    [InlineData(0x0001)]
    [InlineData(0x007F)]
    [InlineData(0xD800)]
    [InlineData(0xDC00)]
    [InlineData(0xFEFF)]
    [InlineData(0x000D)]
    [InlineData(0x0085)]
    [InlineData(0x2028)]
    [InlineData(0x2029)]
    public void FoldedScalarWriter_Write_CharacterThatAFoldedBlockCannotHold_ReturnsReason(int character)
    {
        // Arrange: a value of two lines with the character in the first, built from its UTF-16 code unit so that an
        // unpaired surrogate reaches the writer as it is
        var value = "first " + (char)character + " line\nsecond";

        // Act: write
        var folded = Write(value);

        // Assert: refused with the character reason and nothing written
        Assert.Equal(FoldedScalarWriter.ReasonCharacter, folded.Reason);
        Assert.Empty(folded.Lines);
    }

    /// <summary>
    ///     Validates that a value line that ends in a space or a tab is refused.
    /// </summary>
    [Theory]
    [InlineData("ends with a space \nnext line")]
    [InlineData("ends with a tab\t\nnext line")]
    [InlineData("first\n  \nlast")]
    public void FoldedScalarWriter_Write_LineEndingInWhiteSpace_ReturnsReason(string value)
    {
        // Arrange: a line of the value that ends in white space

        // Act: write
        var folded = Write(value);

        // Assert: refused with the white space reason
        Assert.Equal(FoldedScalarWriter.ReasonTrailingWhite, folded.Reason);
    }

    /// <summary>
    ///     Validates that a value of line feeds only is refused.
    /// </summary>
    [Fact]
    public void FoldedScalarWriter_Write_OnlyLineFeeds_ReturnsReason()
    {
        // Arrange: three line feeds

        // Act: write
        var folded = Write("\n\n\n");

        // Assert: refused, because there is no text
        Assert.Equal(FoldedScalarWriter.ReasonNoText, folded.Reason);
    }

    /// <summary>
    ///     Validates that a value whose folded block would have more blank lines in a row than allowed is refused, and
    ///     is written when the limit allows them.
    /// </summary>
    [Fact]
    public void FoldedScalarWriter_Write_TooManyBlankLines_ReturnsReason()
    {
        // Arrange: two empty lines between two lines of text, which are three blank lines in a folded block

        // Act: write with at most two and at most three blank lines
        var refused = FoldedScalarWriter.Write("a\n\n\nb", 4, 2, 120, _ => false, 2);
        var written = FoldedScalarWriter.Write("a\n\n\nb", 4, 2, 120, _ => false, 3);

        // Assert: refused with two, written with three
        Assert.Equal(FoldedScalarWriter.ReasonBlankLines, refused.Reason);
        Assert.Equal(["a", string.Empty, string.Empty, string.Empty, "b"], written.Lines);
    }

    /// <summary>
    ///     Validates that a word that is longer than the limit is refused, unless the rule accepts the line that holds
    ///     it, which is then a line of its own.
    /// </summary>
    [Fact]
    public void FoldedScalarWriter_Write_WordLongerThanLimit_ReturnsReasonUnlessAccepted()
    {
        // Arrange: a URL of more than 120 characters and two more words
        var url = "https://example.com/" + new string('a', 120);
        var value = url + " and more";

        // Act: write without and with an accepted long line
        var refused = Write(value);
        var accepted = FoldedScalarWriter.Write(value, 4, 2, 120, line => !line.TrimStart().Contains(' '), 2);

        // Assert: refused with the length reason; accepted with the URL on a line of its own
        Assert.Equal(FoldedScalarWriter.ReasonTooLong, refused.Reason);
        Assert.Equal([url, "and more"], accepted.Lines);
    }

    /// <summary>
    ///     Validates that a needed indentation indicator outside of 1 to 9 is refused, and that missing arguments are
    ///     rejected.
    /// </summary>
    [Fact]
    public void FoldedScalarWriter_Write_IndicatorOutOfRangeAndNullArguments_AreRefused()
    {
        // Arrange: a value whose first line starts with a space

        // Act: write with an indicator of 10
        var folded = FoldedScalarWriter.Write(" lead\nnext", 12, 10, 120, _ => false, 2);

        // Assert: refused with the indicator reason; the null value and the null function are named
        Assert.Equal(FoldedScalarWriter.ReasonIndicator, folded.Reason);
        Assert.Equal("value", Assert.Throws<ArgumentNullException>(() => FoldedScalarWriter.Write(null!, 2, 2, 80, _ => false, 2)).ParamName);
        Assert.Equal("isAccepted", Assert.Throws<ArgumentNullException>(() => FoldedScalarWriter.Write("a", 2, 2, 80, null!, 2)).ParamName);
    }

    /// <summary>
    ///     Validates that the folded block of every kind of value reads back as the same value.
    /// </summary>
    [Theory]
    [InlineData("a\nb")]
    [InlineData("a\nb\n")]
    [InlineData("a\nb\n\n\n")]
    [InlineData("\n\nabc def")]
    [InlineData("a\n\nb\n\n\nc")]
    [InlineData("for x in a b; do\n  echo one\ndone\n")]
    [InlineData("if x; then\n  echo one\n\n  echo two\nfi\n")]
    [InlineData("  lead line\nsecond")]
    [InlineData("\tTabbed first line\nsecond")]
    [InlineData("text\n  more\n\n\n  again\nend")]
    [InlineData("the quick brown fox jumps over the lazy dog and keeps running past the end of the line limit of the linter and further\nsecond")]
    public void FoldedScalarWriter_Write_Values_RoundTripThroughSharpYaml(string value)
    {
        // Arrange: a value with line feeds

        // Act: write with an indent of 2 and a limit of 60, and read it back
        var folded = FoldedScalarWriter.Write(value, 2, 2, 60, _ => false, 3);

        // Assert: written, and the same value
        Assert.Null(folded.Reason);
        Assert.Equal(value, ReadBack(folded));
    }
}
