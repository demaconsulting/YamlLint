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

using System.Globalization;
using System.Text;

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     Writes a value as a double-quoted or single-quoted scalar on one line, for the <c>quoted-strings</c> rule.
/// </summary>
/// <remarks>
///     <para>
///         A double-quoted scalar is written with the escapes that YAML defines for every character that cannot
///         stand for itself (<c>\"</c>, <c>\\</c>, line breaks, control characters); a single-quoted scalar doubles
///         its single quotes and is only written for a value of printable characters. The value that the scalar
///         loads to is the one that was given.
///     </para>
///     <para>
///         The class is static, stateless, and safe for concurrent use.
///     </para>
/// </remarks>
internal static class QuotedScalarWriter
{
    /// <summary>
    ///     Writes a value as a double-quoted scalar on one line.
    /// </summary>
    /// <param name="value">The value that the scalar loads to. Must not be <see langword="null"/>.</param>
    /// <returns>The text of the scalar from the opening quote to the closing quote, with every character that cannot stand for itself escaped.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is <see langword="null"/>.</exception>
    public static string WriteDouble(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return "\"" + string.Concat(Encode(value)) + "\"";
    }

    /// <summary>
    ///     Writes a value as a single-quoted scalar on one line.
    /// </summary>
    /// <param name="value">The value that the scalar loads to. Must not be <see langword="null"/>.</param>
    /// <returns>
    ///     The text of the scalar from the opening quote to the closing quote, with every single quote doubled;
    ///     <see langword="null"/> when the value has a character that a single-quoted scalar cannot hold (a tab, a
    ///     line break, or a control or other character that YAML does not allow in text).
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is <see langword="null"/>.</exception>
    public static string? WriteSingle(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var rest = value.AsSpan();
        while (rest.Length > 0)
        {
            if (Rune.DecodeFromUtf16(rest, out var rune, out var consumed) != System.Buffers.OperationStatus.Done)
            {
                return null;
            }

            // The printable characters of the YAML character set, without the tab and the line breaks
            var code = rune.Value;
            var printable = code is (>= 0x20 and <= 0x7E)
                or (>= 0xA0 and <= 0xD7FF)
                or (>= 0xE000 and <= 0xFFFD and not 0xFEFF)
                or (>= 0x10000 and <= 0x10FFFF);
            if (!printable || code is 0x2028 or 0x2029)
            {
                return null;
            }

            rest = rest[consumed..];
        }

        return "'" + value.Replace("'", "''", StringComparison.Ordinal) + "'";
    }

    /// <summary>
    ///     Encodes a value as the units that can stand in a double-quoted scalar; each unit is one character of
    ///     the value, escaped when necessary, and no break is placed inside a unit.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The units.</returns>
    private static List<string> Encode(string value)
    {
        var units = new List<string>();
        var i = 0;
        while (i < value.Length)
        {
            var character = value[i];

            // A surrogate pair is one printable character and stays whole; a lone surrogate is escaped
            if (char.IsHighSurrogate(character) && i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]))
            {
                units.Add(value.Substring(i, 2));
                i += 2;
            }
            else
            {
                units.Add(Escape(character));
                i++;
            }
        }

        return units;
    }

    /// <summary>
    ///     Writes one character the way a double-quoted scalar needs it.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns>The character itself when it can stand for itself, otherwise its escape sequence.</returns>
    private static string Escape(char character) => character switch
    {
        '"' => "\\\"",
        '\\' => "\\\\",
        '\0' => "\\0",
        '\a' => "\\a",
        '\b' => "\\b",
        '\t' => "\\t",
        '\n' => "\\n",
        '\v' => "\\v",
        '\f' => "\\f",
        '\r' => "\\r",
        '\u001b' => "\\e",
        '\u0085' => "\\N",
        '\u00a0' => "\\_",
        '\u2028' => "\\L",
        '\u2029' => "\\P",
        _ when character < ' ' || (character >= '\u007f' && character <= '\u009f') || char.IsSurrogate(character) || character == '\ufeff'
            => "\\u" + ((int)character).ToString("X4", CultureInfo.InvariantCulture),
        _ => character.ToString()
    };
}
