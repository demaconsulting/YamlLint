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

using System.Text;
using DemaConsulting.YamlLint.Linting;

namespace DemaConsulting.YamlLint.Tests.Linting;

/// <summary>
///     Unit tests for <see cref="SourceReader"/>.
/// </summary>
public class SourceReaderTests
{
    /// <summary>
    ///     Builds the bytes of a text behind a byte order mark.
    /// </summary>
    /// <param name="encoding">The encoding, whose preamble is the byte order mark.</param>
    /// <param name="text">The text.</param>
    /// <returns>The preamble followed by the encoded text.</returns>
    private static byte[] WithMark(Encoding encoding, string text) =>
        [.. encoding.GetPreamble(), .. encoding.GetBytes(text)];

    /// <summary>
    ///     Encodes a text that is known to be encodable, and checks that encoding succeeded.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="original">The original bytes.</param>
    /// <returns>The encoded bytes.</returns>
    private static byte[] Encode(string text, byte[] original)
    {
        Assert.True(SourceReader.TryEncode(text, original, out var bytes, out var error), error);
        return bytes;
    }

    /// <summary>
    ///     Validates that UTF-8 without a byte order mark is decoded unchanged.
    /// </summary>
    [Fact]
    public void SourceReader_TryDecode_Utf8WithoutMark_DecodesText()
    {
        // Arrange: UTF-8 bytes of a text with non-ASCII characters and no byte order mark
        var bytes = new UTF8Encoding(false).GetBytes("name: caf\u00E9 \U0001F600\n");

        // Act: decode
        var succeeded = SourceReader.TryDecode(bytes, out var text, out var error);

        // Assert: the text is decoded and there is no error
        Assert.Multiple(
            () => Assert.True(succeeded),
            () => Assert.Equal("name: caf\u00E9 \U0001F600\n", text),
            () => Assert.Null(error));
    }

    /// <summary>
    ///     Validates that every supported byte order mark selects its encoding and is removed.
    /// </summary>
    [Theory]
    [MemberData(nameof(MarkedEncodings))]
    public void SourceReader_TryDecode_ByteOrderMark_SelectsEncodingAndRemovesMark(Encoding encoding)
    {
        // Arrange: a text behind the byte order mark of the encoding
        var bytes = WithMark(encoding, "a: 1\r\nb: \u00E9\r\n");

        // Act: decode
        var succeeded = SourceReader.TryDecode(bytes, out var text, out var error);

        // Assert: the text has no mark and keeps its line endings
        Assert.Multiple(
            () => Assert.True(succeeded),
            () => Assert.Equal("a: 1\r\nb: \u00E9\r\n", text),
            () => Assert.Null(error));
    }

    /// <summary>
    ///     Gets the encodings that have a byte order mark.
    /// </summary>
    /// <returns>One row for each of UTF-8, UTF-16 in both byte orders, and UTF-32 in both byte orders.</returns>
    public static TheoryData<Encoding> MarkedEncodings() =>
    [
        new UTF8Encoding(true),
        new UnicodeEncoding(false, true),
        new UnicodeEncoding(true, true),
        new UTF32Encoding(false, true),
        new UTF32Encoding(true, true)
    ];

    /// <summary>
    ///     Validates that bytes that are not valid UTF-8 are reported instead of replaced.
    /// </summary>
    [Fact]
    public void SourceReader_TryDecode_InvalidUtf8_ReportsError()
    {
        // Arrange: bytes that cannot be UTF-8 (a lone continuation byte)
        byte[] bytes = [0x61, 0x3A, 0x20, 0x80, 0x0A];

        // Act: decode
        var succeeded = SourceReader.TryDecode(bytes, out var text, out var error);

        // Assert: decoding failed with a message that names the encoding
        Assert.Multiple(
            () => Assert.False(succeeded),
            () => Assert.Equal(string.Empty, text),
            () => Assert.Contains("UTF-8", error));
    }

    /// <summary>
    ///     Validates that a UTF-16 text with an odd number of bytes is reported.
    /// </summary>
    [Fact]
    public void SourceReader_TryDecode_TruncatedUtf16_ReportsError()
    {
        // Arrange: a UTF-16 byte order mark followed by one byte
        byte[] bytes = [0xFF, 0xFE, 0x61];

        // Act: decode
        var succeeded = SourceReader.TryDecode(bytes, out _, out var error);

        // Assert: decoding failed with a message that names the encoding
        Assert.Multiple(
            () => Assert.False(succeeded),
            () => Assert.Contains("UTF-16", error));
    }

    /// <summary>
    ///     Validates that an empty file is empty text.
    /// </summary>
    [Fact]
    public void SourceReader_TryDecode_EmptyBytes_ReturnsEmptyText()
    {
        // Arrange: no bytes

        // Act: decode
        var succeeded = SourceReader.TryDecode([], out var text, out var error);

        // Assert: decoding succeeded with the empty text
        Assert.Multiple(
            () => Assert.True(succeeded),
            () => Assert.Equal(string.Empty, text),
            () => Assert.Null(error));
    }

    /// <summary>
    ///     Validates that bytes that are not valid in the encoding that a byte order mark selects are
    ///     reported with a message that names the encoding, instead of being replaced.
    /// </summary>
    [Theory]
    [MemberData(nameof(InvalidMarkedBytes))]
    public void SourceReader_TryDecode_InvalidBytesBehindMark_ReportsErrorNamingEncoding(byte[] bytes, string encodingName)
    {
        // Arrange: bytes behind a byte order mark that the encoding rejects

        // Act: decode
        var succeeded = SourceReader.TryDecode(bytes, out var text, out var error);

        // Assert: decoding failed, the text is empty, and the message names the encoding
        Assert.Multiple(
            () => Assert.False(succeeded),
            () => Assert.Equal(string.Empty, text),
            () => Assert.Contains(encodingName, error));
    }

    /// <summary>
    ///     Gets bytes that are invalid in each encoding that has a byte order mark.
    /// </summary>
    /// <returns>Rows of bytes and the name that the message must contain.</returns>
    public static TheoryData<byte[], string> InvalidMarkedBytes() => new()
    {
        // UTF-8 mark, then a lone continuation byte
        { [0xEF, 0xBB, 0xBF, 0x61, 0x80], "UTF-8" },

        // UTF-16 little endian: a high surrogate without a low one, and an odd number of bytes
        { [0xFF, 0xFE, 0x00, 0xD8, 0x61, 0x00], "UTF-16" },
        { [0xFF, 0xFE, 0x61], "UTF-16" },

        // UTF-16 big endian: a high surrogate without a low one, and an odd number of bytes
        { [0xFE, 0xFF, 0xD8, 0x00, 0x00, 0x61], "UTF-16BE" },
        { [0xFE, 0xFF, 0x00], "UTF-16BE" },

        // UTF-32 little endian: a value above the last code point, and an incomplete value
        { [0xFF, 0xFE, 0x00, 0x00, 0x00, 0x00, 0x11, 0x00], "UTF-32" },
        { [0xFF, 0xFE, 0x00, 0x00, 0x61], "UTF-32" },

        // UTF-32 big endian: a value above the last code point, and an incomplete value
        { [0x00, 0x00, 0xFE, 0xFF, 0x00, 0x11, 0x00, 0x00], "UTF-32BE" },
        { [0x00, 0x00, 0xFE, 0xFF, 0x00, 0x00], "UTF-32BE" }
    };

    /// <summary>
    ///     Validates that a doubled byte order mark is removed completely for every encoding.
    /// </summary>
    [Theory]
    [MemberData(nameof(MarkedEncodings))]
    public void SourceReader_TryDecode_DoubledMark_RemovesBothMarks(Encoding encoding)
    {
        // Arrange: the mark of the encoding, an encoded mark character, and the text
        byte[] bytes = [.. encoding.GetPreamble(), .. encoding.GetPreamble(), .. encoding.GetBytes("a: 1\n")];

        // Act: decode
        var succeeded = SourceReader.TryDecode(bytes, out var text, out var error);

        // Assert: only the text remains
        Assert.Multiple(
            () => Assert.True(succeeded),
            () => Assert.Equal("a: 1\n", text),
            () => Assert.Null(error));
    }

    /// <summary>
    ///     Validates that the UTF-32 little endian mark, which starts like the UTF-16 little endian mark, is
    ///     recognized as UTF-32 and not as UTF-16 with a leading null character.
    /// </summary>
    [Fact]
    public void SourceReader_TryDecode_Utf32LittleEndianMarkOnly_IsEmptyText()
    {
        // Arrange: the four bytes of the UTF-32 little endian mark and nothing else
        byte[] bytes = [0xFF, 0xFE, 0x00, 0x00];

        // Act: decode
        var succeeded = SourceReader.TryDecode(bytes, out var text, out var error);

        // Assert: the text is empty, not a null character
        Assert.Multiple(
            () => Assert.True(succeeded),
            () => Assert.Equal(string.Empty, text),
            () => Assert.Null(error));
    }

    /// <summary>
    ///     Validates that a doubled byte order mark is removed completely.
    /// </summary>
    [Fact]
    public void SourceReader_TryDecode_DoubledUtf8Mark_RemovesBoth()
    {
        // Arrange: two UTF-8 byte order marks before the text
        byte[] bytes = [0xEF, 0xBB, 0xBF, 0xEF, 0xBB, 0xBF, 0x61];

        // Act: decode
        var succeeded = SourceReader.TryDecode(bytes, out var text, out _);

        // Assert: only the text remains
        Assert.Multiple(
            () => Assert.True(succeeded),
            () => Assert.Equal("a", text));
    }

    /// <summary>
    ///     Validates that a null argument is rejected.
    /// </summary>
    [Fact]
    public void SourceReader_TryDecode_NullBytes_ThrowsArgumentNullException()
    {
        // Arrange: no setup required

        // Act and assert: a null array is rejected
        Assert.Throws<ArgumentNullException>(() => SourceReader.TryDecode(null!, out _, out _));
    }

    /// <summary>
    ///     Validates that a text is encoded as UTF-8 without a byte order mark when the original had none.
    /// </summary>
    [Fact]
    public void SourceReader_TryEncode_OriginalUtf8WithoutMark_EncodesUtf8WithoutMark()
    {
        // Arrange: original bytes in UTF-8 without a mark, and a new text with non-ASCII characters
        var original = new UTF8Encoding(false).GetBytes("a: 1\n");
        const string text = "name: caf\u00E9 \U0001F600\n";

        // Act: encode, and decode the result again
        var bytes = Encode(text, original);
        var succeeded = SourceReader.TryDecode(bytes, out var decoded, out _);

        // Assert: the bytes are plain UTF-8 and round trip
        Assert.Multiple(
            () => Assert.Equal(new UTF8Encoding(false).GetBytes(text), bytes),
            () => Assert.True(succeeded),
            () => Assert.Equal(text, decoded));
    }

    /// <summary>
    ///     Validates that a text is encoded in the encoding of the original, with the same byte order mark, for every encoding that has one.
    /// </summary>
    /// <param name="encoding">The encoding of the original bytes.</param>
    [Theory]
    [MemberData(nameof(MarkedEncodings))]
    public void SourceReader_TryEncode_OriginalWithByteOrderMark_KeepsEncodingAndMark(Encoding encoding)
    {
        // Arrange: original bytes behind the mark of the encoding, and a different text with CRLF and a character outside the basic plane
        var original = WithMark(encoding, "a: 1\n");
        const string text = "b: \u00E9 \U0001F600\r\n";

        // Act: encode, and decode the result again
        var bytes = Encode(text, original);
        var succeeded = SourceReader.TryDecode(bytes, out var decoded, out _);

        // Assert: the result is the mark and the text in the encoding, and it round trips
        Assert.Multiple(
            () => Assert.Equal(WithMark(encoding, text), bytes),
            () => Assert.True(succeeded),
            () => Assert.Equal(text, decoded));
    }

    /// <summary>
    ///     Validates that an original without any bytes means UTF-8 without a mark.
    /// </summary>
    [Fact]
    public void SourceReader_TryEncode_EmptyOriginal_EncodesUtf8WithoutMark()
    {
        // Arrange: no original bytes

        // Act: encode a text
        var bytes = Encode("a: 1\n", []);

        // Assert: plain UTF-8
        Assert.Equal(new UTF8Encoding(false).GetBytes("a: 1\n"), bytes);
    }

    /// <summary>
    ///     Validates that an empty text keeps the byte order mark of the original and nothing else.
    /// </summary>
    [Fact]
    public void SourceReader_TryEncode_EmptyText_KeepsOnlyTheMark()
    {
        // Arrange: original bytes with a UTF-16 mark
        var encoding = new UnicodeEncoding(false, true);
        var original = WithMark(encoding, "a: 1\n");

        // Act: encode an empty text, and an empty text for an original without mark
        var withMark = Encode(string.Empty, original);
        var withoutMark = Encode(string.Empty, [0x61]);

        // Assert: only the mark is left in the first case and nothing in the second
        Assert.Multiple(
            () => Assert.Equal(encoding.GetPreamble(), withMark),
            () => Assert.Empty(withoutMark));
    }

    /// <summary>
    ///     Validates that the content of an original that has no mark is not looked at: invalid bytes still mean UTF-8.
    /// </summary>
    [Fact]
    public void SourceReader_TryEncode_OriginalWithInvalidBytesAndNoMark_EncodesUtf8()
    {
        // Arrange: original bytes that are not valid text and have no mark
        byte[] original = [0x80, 0x81, 0x0A];

        // Act: encode
        var bytes = Encode("a: \u00E9\n", original);

        // Assert: UTF-8 without a mark
        Assert.Equal(new UTF8Encoding(false).GetBytes("a: \u00E9\n"), bytes);
    }

    /// <summary>
    ///     Validates that a doubled byte order mark in the original, which decoding removes, comes back as a single mark.
    /// </summary>
    [Fact]
    public void SourceReader_TryEncode_OriginalWithDoubledMark_WritesOneMark()
    {
        // Arrange: original bytes with two UTF-8 marks
        var original = new UTF8Encoding(true).GetPreamble().Concat(WithMark(new UTF8Encoding(true), "a: 1\n")).ToArray();

        // Act: encode
        var bytes = Encode("a: 1\n", original);

        // Assert: one mark and the text
        Assert.Equal(WithMark(new UTF8Encoding(true), "a: 1\n"), bytes);
    }

    /// <summary>
    ///     Validates that a text that has an unpaired surrogate is reported as a failure, whatever the encoding,
    ///     and that nothing is thrown.
    /// </summary>
    /// <param name="encoding">The encoding of the original bytes.</param>
    [Theory]
    [MemberData(nameof(MarkedEncodings))]
    public void SourceReader_TryEncode_UnpairedSurrogate_ReportsErrorNamingEncoding(Encoding encoding)
    {
        // Arrange: original bytes behind the mark, and texts with a lone high and a lone low surrogate
        var original = WithMark(encoding, "a: 1\n");
        var utf8Original = new UTF8Encoding(false).GetBytes("a: 1\n");

        // Act: encode both lone surrogates, for the marked encoding and for UTF-8 without a mark
        var high = SourceReader.TryEncode("a: \uD800\n", original, out var highBytes, out var highError);
        var low = SourceReader.TryEncode("a: \uDC00\n", original, out var lowBytes, out var lowError);
        var plain = SourceReader.TryEncode("a: \uD800\n", utf8Original, out var plainBytes, out var plainError);

        // Assert: each is a failure with no bytes and a message that names the encoding
        Assert.Multiple(
            () => Assert.False(high),
            () => Assert.Empty(highBytes),
            () => Assert.StartsWith("the text cannot be encoded as ", highError, StringComparison.Ordinal),
            () => Assert.False(low),
            () => Assert.Empty(lowBytes),
            () => Assert.StartsWith("the text cannot be encoded as ", lowError, StringComparison.Ordinal),
            () => Assert.False(plain),
            () => Assert.Empty(plainBytes),
            () => Assert.Equal("the text cannot be encoded as UTF-8", plainError));
    }

    /// <summary>
    ///     Validates that a valid pair of surrogates (a character outside the basic plane) is encoded, with no error.
    /// </summary>
    [Fact]
    public void SourceReader_TryEncode_SurrogatePair_Succeeds()
    {
        // Arrange: a text with one character outside the basic plane

        // Act: encode it
        var succeeded = SourceReader.TryEncode("a: \U0001F600\n", [], out var bytes, out var error);

        // Assert: success and no error
        Assert.Multiple(
            () => Assert.True(succeeded),
            () => Assert.Null(error),
            () => Assert.Equal(new UTF8Encoding(false).GetBytes("a: \U0001F600\n"), bytes));
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void SourceReader_TryEncode_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: no setup required

        // Act and assert: a null text and null original bytes are rejected
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => SourceReader.TryEncode(null!, [], out _, out _)),
            () => Assert.Throws<ArgumentNullException>(() => SourceReader.TryEncode("a", null!, out _, out _)));
    }
}
