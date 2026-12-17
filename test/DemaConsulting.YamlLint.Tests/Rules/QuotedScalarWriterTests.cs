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
///     the scalar has to be the value that was written.
/// </remarks>
public class QuotedScalarWriterTests
{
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
    public void QuotedScalarWriter_WriteDouble_ShortValue_IsOneQuotedLine(string value, string expected)
    {
        // Arrange: a value that fits on the first line; a surrogate pair stays whole

        // Act: write it
        var written = QuotedScalarWriter.WriteDouble(value);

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
    public void QuotedScalarWriter_WriteDouble_SpecialCharacter_IsEscaped(string value, string expected)
    {
        // Arrange: a value of a character that is escaped, or of text that contains one

        // Act: write it
        var written = QuotedScalarWriter.WriteDouble(value);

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
    public void QuotedScalarWriter_WriteDouble_PrintableCharacter_IsWrittenAsIs(string value)
    {
        // Arrange: a printable character next to an escaped range

        // Act: write it
        var written = QuotedScalarWriter.WriteDouble(value);

        // Assert: the round trip keeps the value
        Assert.NotNull(written);
        Assert.Equal(value, Parse(written));
    }

    /// <summary>
    ///     Validates that a lone surrogate is written as a \u escape, also next to other characters, and that a
    ///     pair of surrogates that is a high one after a low one is not mistaken for a pair.
    /// </summary>
    [Fact]
    public void QuotedScalarWriter_WriteDouble_LoneSurrogate_IsEscaped()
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
        Assert.Multiple([.. cases.Select(c => (Action)(() => Assert.Equal(c.Expected, QuotedScalarWriter.WriteDouble(c.Value))))]);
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
}
