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
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="QuotedScalarWriter"/>.
/// </summary>
/// <remarks>
///     The decisive check of a produced scalar is the round trip: the text is parsed by YamlDotNet and the value of
///     the scalar has to be the value that was written. Scalars with continuation lines are parsed as the value of a
///     key, so that the continuation lines are indented as they are in a document.
/// </remarks>
public class QuotedScalarWriterTests
{
    /// <summary>
    ///     The length of the text in front of the scalar in the round trip: <c>key: </c>.
    /// </summary>
    private const int KeyLength = 5;

    /// <summary>
    ///     Parses a double-quoted scalar as the value of a key and returns its value.
    /// </summary>
    /// <param name="scalar">The text of the scalar, with its quotes.</param>
    /// <returns>The value of the scalar.</returns>
    private static string Parse(string scalar)
    {
        using var reader = new StringReader("key: " + scalar);
        var parser = new Parser(reader);
        string? value = null;
        var scalars = 0;
        while (parser.MoveNext())
        {
            if (parser.Current is Scalar current)
            {
                // The first scalar is the key, the second one is the value
                scalars++;
                if (scalars == 2)
                {
                    value = current.Value;
                }
            }
        }

        Assert.NotNull(value);
        return value;
    }

    /// <summary>
    ///     Writes a value after a key with an indent of two and checks that it parses back to the same value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="max">The maximum width of a line.</param>
    /// <param name="newLine">The line terminator.</param>
    /// <returns>The written scalar.</returns>
    private static string WriteAndParse(string value, int max, string newLine = "\n")
    {
        var written = QuotedScalarWriter.Write(value, KeyLength, 2, max, newLine);
        Assert.NotNull(written);
        Assert.Equal(value, Parse(written));
        return written;
    }

    /// <summary>
    ///     Validates that a short value is written in quotes on one line.
    /// </summary>
    [Theory]
    [InlineData("hello", "\"hello\"")]
    [InlineData("", "\"\"")]
    [InlineData("a b  c", "\"a b  c\"")]
    [InlineData("it's", "\"it's\"")]
    [InlineData("# not a comment", "\"# not a comment\"")]
    [InlineData("caf\u00e9", "\"caf\u00e9\"")]
    [InlineData("\U0001F600", "\"\U0001F600\"")]
    [InlineData("a\U0001F600b", "\"a\U0001F600b\"")]
    public void QuotedScalarWriter_Write_ShortValue_IsOneQuotedLine(string value, string expected)
    {
        // Arrange: a value that fits on the first line; a surrogate pair stays whole

        // Act: write it
        var written = QuotedScalarWriter.Write(value, KeyLength, 2, 80, "\n");

        // Assert: the value between double quotes
        Assert.Equal(expected, written);
    }

    /// <summary>
    ///     Validates the escapes of the characters that cannot be written as they are.
    /// </summary>
    [Theory]
    [InlineData("\"", "\"\\\"\"")]
    [InlineData("\\", "\"\\\\\"")]
    [InlineData("\n", "\"\\n\"")]
    [InlineData("\t", "\"\\t\"")]
    [InlineData("\r", "\"\\r\"")]
    [InlineData("\0", "\"\\0\"")]
    [InlineData("\a", "\"\\a\"")]
    [InlineData("\b", "\"\\b\"")]
    [InlineData("\v", "\"\\v\"")]
    [InlineData("\f", "\"\\f\"")]
    [InlineData("\u001b", "\"\\e\"")]
    [InlineData("\u0085", "\"\\N\"")]
    [InlineData("\u00a0", "\"\\_\"")]
    [InlineData("\u2028", "\"\\L\"")]
    [InlineData("\u2029", "\"\\P\"")]
    [InlineData("\u0001", "\"\\u0001\"")]
    [InlineData("\u001f", "\"\\u001F\"")]
    [InlineData("\u007f", "\"\\u007F\"")]
    [InlineData("\u009f", "\"\\u009F\"")]
    [InlineData("\ufeff", "\"\\uFEFF\"")]
    [InlineData("a\tb\n", "\"a\\tb\\n\"")]
    public void QuotedScalarWriter_Write_SpecialCharacter_IsEscaped(string value, string expected)
    {
        // Arrange: a value of a character that is escaped, or of text that contains one

        // Act: write it
        var written = QuotedScalarWriter.Write(value, KeyLength, 2, 80, "\n");

        // Assert: the escape sequence, and the value survives a round trip
        Assert.Equal(expected, written);
        Assert.NotNull(written);
        Assert.Equal(value, Parse(written));
    }

    /// <summary>
    ///     Validates that characters just outside the escaped ranges are written as they are.
    /// </summary>
    [Theory]
    [InlineData(" ")]
    [InlineData("~")]
    [InlineData("\u00a1")]
    [InlineData("\u2027")]
    [InlineData("\u2030")]
    public void QuotedScalarWriter_Write_PrintableCharacter_IsWrittenAsIs(string value)
    {
        // Arrange: a printable character next to an escaped range

        // Act: write it
        var written = QuotedScalarWriter.Write(value, KeyLength, 2, 80, "\n");

        // Assert: the round trip keeps the value
        Assert.NotNull(written);
        Assert.Equal(value, Parse(written));
    }

    /// <summary>
    ///     Validates that a lone surrogate is written as a \u escape, also next to other characters, and that a
    ///     pair of surrogates that is a high one after a low one is not mistaken for a pair.
    /// </summary>
    [Fact]
    public void QuotedScalarWriter_Write_LoneSurrogate_IsEscaped()
    {
        // Arrange: lone surrogates, built from code units because a theory cannot carry them
        var cases = new[]
        {
            (Value: ((char)0xD83D).ToString(), Expected: "\"\\uD83D\""),
            (Value: ((char)0xDE00).ToString(), Expected: "\"\\uDE00\""),
            (Value: new string([(char)0xDE00, (char)0xD83D]), Expected: "\"\\uDE00\\uD83D\""),
            (Value: new string([(char)0xD83D, 'x']), Expected: "\"\\uD83Dx\"")
        };

        // Act and assert: each lone surrogate is an escape
        Assert.Multiple([.. cases.Select(c => (Action)(() => Assert.Equal(c.Expected, QuotedScalarWriter.Write(c.Value, KeyLength, 2, 80, "\n"))))]);
    }

    /// <summary>
    ///     Validates that a value with spaces is broken after a space, and that the pieces are within the limits.
    /// </summary>
    [Fact]
    public void QuotedScalarWriter_Write_LongValueWithSpaces_BreaksAfterSpacesWithinTheLimit()
    {
        // Arrange: a sentence of 120 characters, a limit of 40, an indent of 2 and a key of five characters
        var value = string.Join(' ', Enumerable.Repeat("lorem ipsum", 11));

        // Act: write it
        var written = WriteAndParse(value, 40);

        // Assert: the first line fits behind the key, the others fit with their indent, every continued line ends
        // with a backslash, and the breaks come after a space
        var lines = written.Split('\n');
        Assert.True(lines.Length > 2);
        Assert.True(KeyLength + lines[0].Length <= 40);
        Assert.All(lines.Skip(1), line => Assert.True(line.Length <= 40));
        Assert.All(lines.Take(lines.Length - 1), line => Assert.EndsWith(" \\", line, StringComparison.Ordinal));
        Assert.All(lines.Skip(1), line => Assert.StartsWith("  ", line, StringComparison.Ordinal));
        Assert.EndsWith("\"", lines[^1], StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a value without spaces is cut where the line is full.
    /// </summary>
    [Fact]
    public void QuotedScalarWriter_Write_LongValueWithoutSpaces_CutsWhereTheLineIsFull()
    {
        // Arrange: 100 characters without a space and a limit of 30
        var value = new string('x', 100);

        // Act: write it
        var written = WriteAndParse(value, 30);

        // Assert: every line is within the limit, and the first line is filled up to the limit with its backslash
        var lines = written.Split('\n');
        Assert.True(KeyLength + lines[0].Length <= 30);
        Assert.Equal(30, KeyLength + lines[0].Length);
        Assert.All(lines.Skip(1), line => Assert.True(line.Length <= 30));
    }

    /// <summary>
    ///     Validates that a space that would start a continuation line is written as an escaped space so that it is
    ///     not lost.
    /// </summary>
    [Fact]
    public void QuotedScalarWriter_Write_SpaceAtStartOfContinuationLine_IsEscaped()
    {
        // Arrange: a run of spaces so long that a line has to start inside of it
        var value = "ab" + new string(' ', 60) + "cd";

        // Act: write it
        var written = WriteAndParse(value, 30);

        // Assert: at least one continuation line starts with the escaped space
        var lines = written.Split('\n');
        Assert.Contains(lines.Skip(1), line => line.StartsWith("  \\ ", StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that an escape sequence is never cut in two.
    /// </summary>
    [Fact]
    public void QuotedScalarWriter_Write_ManyEscapes_AreNotSplitAcrossLines()
    {
        // Arrange: a value of 60 line feeds, whose escapes are two characters wide, and an odd line width
        var value = new string('\n', 60);

        // Act: write it
        var written = WriteAndParse(value, 21);

        // Assert: the lines are within the limit, and the round trip held
        Assert.All(written.Split('\n'), line => Assert.True(line.Length <= 21));
    }

    /// <summary>
    ///     Validates that a surrogate pair is never cut in two by a line break.
    /// </summary>
    [Fact]
    public void QuotedScalarWriter_Write_ManySurrogatePairs_AreNotSplitAcrossLines()
    {
        // Arrange: 40 characters outside the basic plane
        var value = string.Concat(Enumerable.Repeat("\U0001F600", 40));

        // Act: write it
        var written = WriteAndParse(value, 20);

        // Assert: no line contains a lone surrogate
        Assert.All(written.Split('\n'), line =>
        {
            for (var i = 0; i < line.Length; i++)
            {
                Assert.False(char.IsHighSurrogate(line[i]) && (i + 1 >= line.Length || !char.IsLowSurrogate(line[i + 1])));
            }
        });
    }

    /// <summary>
    ///     Validates that the given line terminator is written between the lines, and that carriage returns and
    ///     line feeds do not change the value.
    /// </summary>
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void QuotedScalarWriter_Write_NewLine_SeparatesTheLines(string newLine)
    {
        // Arrange: a value that needs several lines
        var value = string.Join(' ', Enumerable.Repeat("word", 30));

        // Act: write it with the terminator
        var written = WriteAndParse(value, 30, newLine);

        // Assert: the terminator is used between all lines, and no other line break is there
        var lines = written.Split(newLine);
        Assert.True(lines.Length > 2);
        Assert.Equal(written, string.Join(newLine, lines));
        Assert.Equal(lines.Length - 1, written.Count(c => c == '\n'));
    }

    /// <summary>
    ///     Validates the widths: the first line is exactly as wide as the room that remains behind the key, the other
    ///     lines as wide as the room behind their indent.
    /// </summary>
    [Theory]
    [InlineData(10, 4, 20)]
    [InlineData(0, 0, 40)]
    [InlineData(30, 10, 50)]
    public void QuotedScalarWriter_Write_FirstLineLengthAndIndent_AreRespected(int firstLineLength, int indent, int max)
    {
        // Arrange: 200 characters without a space
        var value = new string('x', 200);

        // Act: write it
        var written = QuotedScalarWriter.Write(value, firstLineLength, indent, max, "\n");

        // Assert: the widths of the lines, including the indent, are within the limit and the lines are filled up
        Assert.NotNull(written);
        var lines = written.Split('\n');
        Assert.Equal(max, firstLineLength + lines[0].Length);
        Assert.All(lines.Skip(1).Take(lines.Length - 2), line => Assert.Equal(max, line.Length));
        Assert.All(lines.Skip(1), line => Assert.StartsWith(new string(' ', indent), line, StringComparison.Ordinal));
        Assert.Equal(value, string.Concat(lines.Select(line => line.Trim().Trim('"', '\\'))));
    }

    /// <summary>
    ///     Validates the smallest first line that has room: three characters of room are needed for the quote, one
    ///     character, and the backslash.
    /// </summary>
    [Theory]
    [InlineData(7, true)]
    [InlineData(8, false)]
    [InlineData(0, true)]
    public void QuotedScalarWriter_Write_FirstLineRoom_NeedsOneCharacterBesideTheQuoteAndBackslash(int firstLineLength, bool expected)
    {
        // Arrange: a limit of ten and a value that does not fit on the first line

        // Act: write it
        var written = QuotedScalarWriter.Write("abcdefghijklmnop", firstLineLength, 2, 10, "\n");

        // Assert: with room for one character on the first line a result exists; with none it does not
        Assert.Equal(expected, written is not null);
    }

    /// <summary>
    ///     Validates the smallest continuation line that has room: two characters of room are needed behind the
    ///     indent and the backslash.
    /// </summary>
    [Theory]
    [InlineData(7, true)]
    [InlineData(8, false)]
    [InlineData(9, false)]
    [InlineData(0, true)]
    public void QuotedScalarWriter_Write_ContinuationRoom_NeedsTwoCharactersBesideIndentAndBackslash(int indent, bool expected)
    {
        // Arrange: a limit of ten and a value that needs several lines

        // Act: write it
        var written = QuotedScalarWriter.Write("abcdefghijklmnop", 2, indent, 10, "\n");

        // Assert: with room for two characters after the indent a result exists; with less it does not
        Assert.Equal(expected, written is not null);
    }

    /// <summary>
    ///     Validates that a value that would fit on the first line still gets no result when the continuation lines
    ///     have no room, because the limits are checked first.
    /// </summary>
    [Fact]
    public void QuotedScalarWriter_Write_NoRoomForContinuationLines_ReturnsNullEvenForShortValue()
    {
        // Arrange: an indent that leaves no room

        // Act: write a short value
        var written = QuotedScalarWriter.Write("ab", 0, 30, 30, "\n");

        // Assert: no result
        Assert.Null(written);
    }

    /// <summary>
    ///     Validates that a first line that is already beyond the limit gets no result.
    /// </summary>
    [Fact]
    public void QuotedScalarWriter_Write_FirstLineBeyondLimit_ReturnsNull()
    {
        // Arrange: a key that is longer than the limit

        // Act: write a value
        var written = QuotedScalarWriter.Write("abc", 100, 2, 80, "\n");

        // Assert: no result
        Assert.Null(written);
    }

    /// <summary>
    ///     Validates that a value that is exactly as wide as the room is written on one line.
    /// </summary>
    [Fact]
    public void QuotedScalarWriter_Write_ValueExactlyFillsTheFirstLine_IsOneLine()
    {
        // Arrange: a limit of 20, a key of five characters, so that room remains for 13 characters and the quotes
        var value = new string('x', 13);

        // Act: write it
        var written = QuotedScalarWriter.Write(value, KeyLength, 2, 20, "\n");

        // Assert: one line of exactly the limit
        Assert.NotNull(written);
        Assert.DoesNotContain('\n', written);
        Assert.Equal(20, KeyLength + written.Length);
    }

    /// <summary>
    ///     Validates that a value one character wider than the room goes to a second line.
    /// </summary>
    [Fact]
    public void QuotedScalarWriter_Write_ValueOneCharacterTooWide_UsesTwoLines()
    {
        // Arrange: one more character than the room of the previous test
        var value = new string('x', 14);

        // Act: write it
        var written = WriteAndParse(value, 20);

        // Assert: two lines
        Assert.Equal(2, written.Split('\n').Length);
    }

    /// <summary>
    ///     Validates that a text with every kind of content round-trips at several widths.
    /// </summary>
    [Theory]
    [InlineData(12)]
    [InlineData(17)]
    [InlineData(25)]
    [InlineData(40)]
    [InlineData(80)]
    public void QuotedScalarWriter_Write_MixedValue_RoundTripsAtEveryWidth(int max)
    {
        // Arrange: text with words, runs of spaces, escapes, a quote, a backslash, a tab, and non-ASCII characters
        const string value = "He said \"go\\now\"  and   left\tat 9\nthen \U0001F600 came back \u00e9\u00e8   ";

        // Act and assert: the written scalar parses back to the same value
        WriteAndParse(value, max);
    }

    /// <summary>
    ///     Validates that a value that ends in spaces keeps them.
    /// </summary>
    [Fact]
    public void QuotedScalarWriter_Write_TrailingSpaces_AreKept()
    {
        // Arrange: words followed by spaces that fall on a line break
        var value = string.Join(' ', Enumerable.Repeat("abcd", 10)) + "      ";

        // Act and assert: the round trip keeps the trailing spaces
        WriteAndParse(value, 24);
    }

    /// <summary>
    ///     Validates that a value is written on one line as a double-quoted scalar that parses back to the value,
    ///     with the characters that cannot stand for themselves escaped.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="expected">The expected text.</param>
    [Theory]
    [InlineData("hello", "\"hello\"")]
    [InlineData("", "\"\"")]
    [InlineData("a \"quoted\" word", "\"a \\\"quoted\\\" word\"")]
    [InlineData("back\\slash", "\"back\\\\slash\"")]
    [InlineData("tab\tand\nline", "\"tab\\tand\\nline\"")]
    [InlineData("\u0001\u007f", "\"\\u0001\\u007F\"")]
    [InlineData("caf\u00e9 \U0001F600", "\"caf\u00e9 \U0001F600\"")]
    public void QuotedScalarWriter_WriteDouble_Value_IsEscapedAndRoundTrips(string value, string expected)
    {
        // Arrange: values with and without characters that need an escape

        // Act: write the scalar
        var written = QuotedScalarWriter.WriteDouble(value);

        // Assert: the text is as expected, and the parser reads the value back
        Assert.Equal(expected, written);
        Assert.Equal(value, Parse(written));
    }

    /// <summary>
    ///     Validates that a value is written on one line as a single-quoted scalar with the quotes doubled, and
    ///     that the scalar parses back to the value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="expected">The expected text.</param>
    [Theory]
    [InlineData("hello", "'hello'")]
    [InlineData("", "''")]
    [InlineData("it's", "'it''s'")]
    [InlineData("a \"b\" \\ c", "'a \"b\" \\ c'")]
    [InlineData("caf\u00e9 \U0001F600", "'caf\u00e9 \U0001F600'")]
    public void QuotedScalarWriter_WriteSingle_Value_IsQuotedAndRoundTrips(string value, string expected)
    {
        // Arrange: values that a single-quoted scalar can hold

        // Act: write the scalar
        var written = QuotedScalarWriter.WriteSingle(value);

        // Assert: the text is as expected, and the parser reads the value back
        Assert.Equal(expected, written);
        Assert.NotNull(written);
        Assert.Equal(value, Parse(written));
    }

    /// <summary>
    ///     Validates that no single-quoted scalar is written for a value that has a character that it cannot hold.
    /// </summary>
    /// <param name="value">The value.</param>
    [Theory]
    [InlineData("tab\tx")]
    [InlineData("line\nbreak")]
    [InlineData("carriage\rreturn")]
    [InlineData("\u0001")]
    [InlineData("\u007f")]
    [InlineData("\u0085")]
    [InlineData("\u2028")]
    [InlineData("\ufeff")]
    public void QuotedScalarWriter_WriteSingle_UnrepresentableValue_ReturnsNull(string value)
    {
        // Arrange: values with a character outside the printable set

        // Act and assert: there is no single-quoted spelling
        Assert.Null(QuotedScalarWriter.WriteSingle(value));
    }

    /// <summary>
    ///     Validates that a lone surrogate has no single-quoted spelling; it is built from a code unit because a
    ///     theory cannot carry it.
    /// </summary>
    [Fact]
    public void QuotedScalarWriter_WriteSingle_LoneSurrogate_ReturnsNull()
    {
        // Arrange: a text with a lone high surrogate
        var value = "lone" + (char)0xD800 + "surrogate";

        // Act and assert: there is no single-quoted spelling
        Assert.Null(QuotedScalarWriter.WriteSingle(value));
    }

    /// <summary>
    ///     Validates that null arguments of the one-line writers are rejected.
    /// </summary>
    [Fact]
    public void QuotedScalarWriter_WriteOneLine_NullValue_ThrowsArgumentNullException()
    {
        // Arrange: no value

        // Act and assert: each writer names the argument
        Assert.Equal("value", Assert.Throws<ArgumentNullException>(() => QuotedScalarWriter.WriteDouble(null!)).ParamName);
        Assert.Equal("value", Assert.Throws<ArgumentNullException>(() => QuotedScalarWriter.WriteSingle(null!)).ParamName);
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void QuotedScalarWriter_Write_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: no value and no line terminator

        // Act and assert: each is named
        Assert.Equal("value", Assert.Throws<ArgumentNullException>(() => QuotedScalarWriter.Write(null!, 0, 0, 80, "\n")).ParamName);
        Assert.Equal("newLine", Assert.Throws<ArgumentNullException>(() => QuotedScalarWriter.Write("a", 0, 0, 80, null!)).ParamName);
    }

    /// <summary>
    ///     Validates that a line that ends with an escaped line feed ends the line of the text, so that the lines of
    ///     a text stay lines of the scalar, and that the value is the same.
    /// </summary>
    [Theory]
    [InlineData("one\ntwo", "\"one\\n\\\n  two\"")]
    [InlineData("one\ntwo\n", "\"one\\n\\\n  two\\n\"")]
    [InlineData("one\n\ntwo", "\"one\\n\\\n  \\n\\\n  two\"")]
    [InlineData("one\n two", "\"one\\n\\\n  \\ two\"")]
    [InlineData("\n", "\"\\n\"")]
    public void QuotedScalarWriter_Write_LineFeed_EndsTheLineOfTheText(string value, string expected)
    {
        // Arrange: a text of several lines, written with room for all of it on a line

        // Act: write it
        var written = QuotedScalarWriter.Write(value, KeyLength, 2, 80, "\n");

        // Assert: one line of the text on each line of the scalar, and the value is the same
        Assert.Equal(expected, written);
        Assert.Equal(value, Parse(written!));
    }

    /// <summary>
    ///     Validates that a line of the text that is longer than the limit is still broken to the limit.
    /// </summary>
    [Fact]
    public void QuotedScalarWriter_Write_LongLineOfAText_IsStillBrokenToTheLimit()
    {
        // Arrange: two lines of text of which the first is longer than the limit
        var value = "aaaa bbbb cccc dddd eeee ffff\nshort";

        // Act: write it with a limit of 20
        var written = WriteAndParse(value, 20);

        // Assert: no line is longer than the limit and the line feed still ends a line
        Assert.All(written.Split('\n'), line => Assert.True(line.Length <= 20, line));
        Assert.Contains("\\n\\", written, StringComparison.Ordinal);
    }
}
