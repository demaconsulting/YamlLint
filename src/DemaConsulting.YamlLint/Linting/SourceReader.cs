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

using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace DemaConsulting.YamlLint.Linting;

/// <summary>
///     Turns the bytes of a file into the text that is linted.
/// </summary>
/// <remarks>
///     <para>
///         A byte order mark selects the encoding (UTF-8, UTF-16 in either byte order, or UTF-32 in either
///         byte order) and is removed from the text. A file without a byte order mark must be valid UTF-8;
///         bytes that are not valid UTF-8 are reported rather than replaced, because replacement characters
///         would make the line lengths and the columns of the problems wrong. No newline normalization is
///         applied, so the rules that check line endings see exactly what is in the file.
///     </para>
///     <para>
///         The unit is stateless and safe for concurrent use. It performs no file system access.
///     </para>
/// </remarks>
internal static class SourceReader
{
    /// <summary>
    ///     The character that a byte order mark decodes to.
    /// </summary>
    internal const char ByteOrderMarkCharacter = (char)65279;

    /// <summary>
    ///     The byte order marks that select an encoding, longest first so that the UTF-32 little endian
    ///     mark, which starts like the UTF-16 little endian mark, is tried before it.
    /// </summary>
    private static readonly (byte[] Mark, Encoding Encoding)[] Marks =
    [
        ([0xFF, 0xFE, 0x00, 0x00], new UTF32Encoding(false, true, true)),
        ([0x00, 0x00, 0xFE, 0xFF], new UTF32Encoding(true, true, true)),
        ([0xEF, 0xBB, 0xBF], new UTF8Encoding(true, true)),
        ([0xFF, 0xFE], new UnicodeEncoding(false, true, true)),
        ([0xFE, 0xFF], new UnicodeEncoding(true, true, true))
    ];

    /// <summary>
    ///     The encoding of a file without a byte order mark: UTF-8 that rejects invalid bytes.
    /// </summary>
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>
    ///     Decodes the bytes of a file.
    /// </summary>
    /// <param name="bytes">The content of the file. Must not be <see langword="null"/>.</param>
    /// <param name="text">
    ///     Receives the decoded text without a byte order mark; the empty string when decoding fails.
    /// </param>
    /// <param name="error">
    ///     Receives a message that tells a user why the bytes cannot be read as text; <see langword="null"/>
    ///     when decoding succeeds.
    /// </param>
    /// <returns><see langword="true"/> when the bytes were decoded; <see langword="false"/> otherwise.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="bytes"/> is <see langword="null"/>.</exception>
    public static bool TryDecode(byte[] bytes, out string text, [NotNullWhen(false)] out string? error)
    {
        ArgumentNullException.ThrowIfNull(bytes);

        // A byte order mark decides the encoding; without one the file must be UTF-8
        var (encoding, markLength, name) = Detect(bytes);
        try
        {
            text = encoding.GetString(bytes, markLength, bytes.Length - markLength);
        }
        catch (DecoderFallbackException)
        {
            text = string.Empty;
            error = $"the file is not valid {name} text";
            return false;
        }

        // An encoded byte order mark behind the real one (a doubled mark) is dropped as well
        if (text.Length > 0 && text[0] == ByteOrderMarkCharacter)
        {
            text = text[1..];
        }

        error = null;
        return true;
    }

    /// <summary>
    ///     Encodes a text in the encoding of the file that it was read from, with the same byte order mark.
    /// </summary>
    /// <param name="text">The text to encode. Must not be <see langword="null"/>.</param>
    /// <param name="original">
    ///     The bytes that the text was decoded from; they decide the encoding and the byte order mark. Must not
    ///     be <see langword="null"/>.
    /// </param>
    /// <param name="bytes">
    ///     Receives the byte order mark of <paramref name="original"/> when it has one, followed by the text in
    ///     the same encoding (UTF-8 when there was no mark); empty when encoding fails.
    /// </param>
    /// <param name="error">
    ///     Receives a message that tells a user why the text cannot be encoded (an unpaired surrogate);
    ///     <see langword="null"/> when encoding succeeds.
    /// </param>
    /// <returns><see langword="true"/> when the text was encoded; <see langword="false"/> otherwise.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    public static bool TryEncode(string text, byte[] original, out byte[] bytes, [NotNullWhen(false)] out string? error)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(original);

        var (encoding, markLength, name) = Detect(original);
        byte[] body;
        try
        {
            body = encoding.GetBytes(text);
        }
        catch (EncoderFallbackException)
        {
            // Only an unpaired surrogate cannot be encoded; replacing it would change the file
            bytes = [];
            error = $"the text cannot be encoded as {name}";
            return false;
        }

        bytes = new byte[markLength + body.Length];
        original.AsSpan(0, markLength).CopyTo(bytes);
        body.CopyTo(bytes, markLength);
        error = null;
        return true;
    }

    /// <summary>
    ///     Finds the encoding of the bytes from their byte order mark.
    /// </summary>
    /// <param name="bytes">The content of the file.</param>
    /// <returns>The encoding, the length of the byte order mark in bytes (0 when there is none), and a display name.</returns>
    private static (Encoding Encoding, int MarkLength, string Name) Detect(byte[] bytes)
    {
        foreach (var (mark, encoding) in Marks)
        {
            if (bytes.AsSpan().StartsWith(mark))
            {
                return (encoding, mark.Length, encoding.WebName.ToUpperInvariant());
            }
        }

        return (StrictUtf8, 0, "UTF-8");
    }
}
