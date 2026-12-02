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

namespace DemaConsulting.YamlLint.Verify.Corpus;

/// <summary>
///     Reads the text of a file the way the checks need it.
/// </summary>
/// <remarks>
///     The file must be UTF-8 (a byte order mark is removed) and must not contain NUL characters. Everything else
///     (UTF-16, other encodings) is reported as unreadable instead of being guessed. Stateless and thread-safe.
/// </remarks>
internal static class FileText
{
    /// <summary>
    ///     The strict decoder: invalid bytes throw instead of becoming replacement characters.
    /// </summary>
    private static readonly UTF8Encoding Strict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>
    ///     Reads a file.
    /// </summary>
    /// <param name="path">The full path of the file. Must not be null.</param>
    /// <param name="text">Receives the text without a byte order mark.</param>
    /// <param name="reason">Receives why the file cannot be used, or the empty string.</param>
    /// <returns><see langword="true"/> when the file is readable UTF-8 text.</returns>
    public static bool TryRead(string path, out string text, out string reason)
    {
        ArgumentNullException.ThrowIfNull(path);
        text = string.Empty;
        reason = string.Empty;
        byte[] bytes;
        try
        {
            bytes = File.ReadAllBytes(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            reason = ex.Message;
            return false;
        }

        return TryDecode(bytes, out text, out reason);
    }

    /// <summary>
    ///     Decodes the bytes of a file.
    /// </summary>
    /// <param name="bytes">The bytes. Must not be null.</param>
    /// <param name="text">Receives the text without a byte order mark.</param>
    /// <param name="reason">Receives why the bytes cannot be used, or the empty string.</param>
    /// <returns><see langword="true"/> when the bytes are UTF-8 text.</returns>
    public static bool TryDecode(byte[] bytes, out string text, out string reason)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        text = string.Empty;
        reason = string.Empty;
        if (bytes.Length >= 2 && ((bytes[0] == 0xFF && bytes[1] == 0xFE) || (bytes[0] == 0xFE && bytes[1] == 0xFF)))
        {
            reason = "the file is UTF-16, which the verifier does not read";
            return false;
        }

        if (Array.IndexOf(bytes, (byte)0) >= 0)
        {
            reason = "the file contains NUL characters";
            return false;
        }

        try
        {
            var decoded = Strict.GetString(bytes);
            text = decoded.Length > 0 && decoded[0] == '\uFEFF' ? decoded[1..] : decoded;
            return true;
        }
        catch (DecoderFallbackException)
        {
            reason = "the file is not valid UTF-8";
            return false;
        }
    }
}
