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
using System.Text.RegularExpressions;
using YamlDotNet.Core;
using YamlDotNet.Core.Tokens;

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     Decides whether the text of a string value can be written without quotes: the decision that the
///     <c>quoted-strings</c> rule makes for <c>required: only-when-needed</c>, and that a fixer needs to add or
///     remove quotes without changing a value.
/// </summary>
/// <remarks>
///     <para>
///         A string needs quotes when writing it as a plain scalar would load a different value. That has two
///         causes. The plain text can resolve to another type under the YAML 1.1 rules that yamllint and
///         PyYAML use (<see cref="ResolvesToString"/>): <c>true</c>, <c>yes</c>, <c>on</c>, <c>null</c>, <c>~</c>,
///         <c>12</c>, <c>0o7</c>, <c>1_000</c>, <c>1:30</c>, <c>1.5</c>, <c>2001-01-01</c>, <c>&lt;&lt;</c>, <c>=</c>, and the
///         empty text are not strings. Or the text cannot be read back as one plain scalar with the same value
///         (<see cref="CanBePlain"/>): it has leading or trailing white space, a tab, a line break, or a character
///         that YAML does not allow in text; it starts with an indicator such as <c>-</c>, <c>?</c>, <c>:</c>, <c>#</c>,
///         <c>&amp;</c>, <c>*</c>, <c>!</c>, <c>|</c>, <c>&gt;</c>, <c>'</c>, <c>"</c>, <c>%</c>, <c>@</c>, <c>`</c>, <c>[</c>, or <c>{</c> (where it
///         means something else); or it holds <c>: </c> or <c> #</c>. In a flow collection the characters
///         <c>,</c>, <c>[</c>, <c>]</c>, <c>{</c>, and <c>}</c> need quotes too. A tab in a value is treated as needing quotes,
///         as yamllint does, although YAML allows a tab inside a plain scalar.
///     </para>
///     <para>
///         The second check scans the candidate text with the YAML scanner in the position of a value of a block
///         mapping entry (<c>key: VALUE</c>) and accepts it only when the scanner reads exactly one plain scalar with
///         the same value; inside a flow collection the flow indicators are refused as well, because yamllint does
///         so. The class is stateless and safe for concurrent use; it performs no I/O.
///     </para>
/// </remarks>
internal static class ScalarQuoting
{
    /// <summary>
    ///     The number of tokens that the scanner gives for <c>key: VALUE</c> when VALUE is one plain scalar.
    /// </summary>
    private const int ExpectedTokens = 8;

    /// <summary>
    ///     The index of the token of VALUE in the tokens of <c>key: VALUE</c>.
    /// </summary>
    private const int ValueScalarIndex = 5;

    /// <summary>
    ///     The characters that end or structure a plain scalar inside a flow collection.
    /// </summary>
    private static readonly char[] FlowIndicators = [',', '[', ']', '{', '}'];

    /// <summary>
    ///     The YAML 1.1 boolean values.
    /// </summary>
    private static readonly Regex BooleanPattern = new(
        "^(?:yes|Yes|YES|no|No|NO|true|True|TRUE|false|False|FALSE|on|On|ON|off|Off|OFF)$",
        RegexOptions.CultureInvariant,
        PatternSet.MatchTimeout);

    /// <summary>
    ///     The YAML 1.1 floating-point numbers, including sexagesimal numbers, infinity, and not a number.
    /// </summary>
    private static readonly Regex FloatPattern = new(
        "^(?:[-+]?(?:[0-9][0-9_]*)\\.[0-9_]*(?:[eE][-+][0-9]+)?"
        + "|\\.[0-9][0-9_]*(?:[eE][-+][0-9]+)?"
        + "|[-+]?[0-9][0-9_]*(?::[0-5]?[0-9])+\\.[0-9_]*"
        + "|[-+]?\\.(?:inf|Inf|INF)"
        + "|\\.(?:nan|NaN|NAN))$",
        RegexOptions.CultureInvariant,
        PatternSet.MatchTimeout);

    /// <summary>
    ///     The YAML 1.1 integers: binary, octal, decimal, hexadecimal, and sexagesimal.
    /// </summary>
    private static readonly Regex IntegerPattern = new(
        "^(?:[-+]?0b[0-1_]+"
        + "|[-+]?0[0-7_]+"
        + "|[-+]?0o[0-7_]+"
        + "|[-+]?(?:0|[1-9][0-9_]*)"
        + "|[-+]?0x[0-9a-fA-F_]+"
        + "|[-+]?[1-9][0-9_]*(?::[0-5]?[0-9])+)$",
        RegexOptions.CultureInvariant,
        PatternSet.MatchTimeout);

    /// <summary>
    ///     The YAML 1.1 null values, including the empty text.
    /// </summary>
    private static readonly Regex NullPattern = new("^(?:~|null|Null|NULL|)$", RegexOptions.CultureInvariant,
        PatternSet.MatchTimeout);

    /// <summary>
    ///     The YAML 1.1 timestamps.
    /// </summary>
    private static readonly Regex TimestampPattern = new(
        "^(?:[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]"
        + "|[0-9][0-9][0-9][0-9]-[0-9][0-9]?-[0-9][0-9]?(?:[Tt]|[ \\t]+)[0-9][0-9]?:[0-9][0-9]:[0-9][0-9]"
        + "(?:\\.[0-9]*)?(?:[ \\t]*(?:Z|[-+][0-9][0-9]?(?::[0-9][0-9])?))?)$",
        RegexOptions.CultureInvariant,
        PatternSet.MatchTimeout);

    /// <summary>
    ///     The YAML 1.1 merge key and value indicator, which are not strings either.
    /// </summary>
    private static readonly Regex MergePattern = new("^(?:<<|=)$", RegexOptions.CultureInvariant,
        PatternSet.MatchTimeout);

    /// <summary>
    ///     Determines whether a text, written as a plain scalar, loads as a string under the YAML 1.1 rules.
    /// </summary>
    /// <param name="value">The text. Must not be <see langword="null"/>.</param>
    /// <returns>
    ///     <see langword="false"/> when the text resolves to a boolean, integer, floating-point number, timestamp,
    ///     null (including the empty text), or the merge or value indicator; <see langword="true"/> otherwise.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is <see langword="null"/>.</exception>
    public static bool ResolvesToString(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return !(BooleanPattern.IsMatch(value)
            || FloatPattern.IsMatch(value)
            || IntegerPattern.IsMatch(value)
            || NullPattern.IsMatch(value)
            || TimestampPattern.IsMatch(value)
            || MergePattern.IsMatch(value));
    }

    /// <summary>
    ///     Determines whether a text can be written as one plain scalar that the YAML scanner reads back with
    ///     the same value.
    /// </summary>
    /// <param name="value">The text. Must not be <see langword="null"/>.</param>
    /// <param name="inFlow">Whether the scalar is written inside a flow collection (<c>[...]</c> or <c>{...}</c>).</param>
    /// <returns>
    ///     <see langword="true"/> when the scanner reads the text, as the value of a block mapping entry, as a
    ///     single plain scalar equal to the text, and, inside a flow collection, the text has none of the flow
    ///     indicators <c>,</c>, <c>[</c>, <c>]</c>, <c>{</c>, and <c>}</c>. The empty text, a text that has a tab, a line
    ///     break, or a character that YAML does not allow, and every text that the scanner reads as anything else or
    ///     rejects give <see langword="false"/>.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is <see langword="null"/>.</exception>
    public static bool CanBePlain(string value, bool inFlow)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Length == 0 || !IsPlainSafe(value) || (inFlow && value.AsSpan().IndexOfAny(FlowIndicators) >= 0))
        {
            return false;
        }

        var tokens = new List<Token>();
        try
        {
            using var reader = new StringReader("key: " + value);
            var scanner = new Scanner(reader, skipComments: true);
            while (scanner.MoveNext())
            {
                if (scanner.Current is Error)
                {
                    return false;
                }

                tokens.Add(scanner.Current!);
            }
        }
        catch (Exception exception) when (TokenFailure.IsParserFailure(exception))
        {
            return false;
        }

        // The tokens are stream start, block mapping start, key, scalar, value, the scalar under test, block end,
        // and stream end
        return tokens.Count == ExpectedTokens
            && tokens[ValueScalarIndex] is YamlDotNet.Core.Tokens.Scalar { Style: ScalarStyle.Plain } scalar
            && string.Equals(scalar.Value, value, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Determines whether a string needs quotes to keep its value when it is written as a scalar.
    /// </summary>
    /// <param name="value">The decoded value of the string. Must not be <see langword="null"/>.</param>
    /// <param name="inFlow">Whether the scalar is written inside a flow collection.</param>
    /// <returns>
    ///     <see langword="true"/> when the text resolves to another type or cannot be read back as one plain scalar
    ///     with the same value; <see langword="false"/> when writing it without quotes loads the same string.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is <see langword="null"/>.</exception>
    public static bool RequiresQuotes(string value, bool inFlow) => !ResolvesToString(value) || !CanBePlain(value, inFlow);

    /// <summary>
    ///     Determines whether a string that is written as a plain scalar inside a flow collection would be read as
    ///     something else by some YAML loader, although the YAML scanner reads it back with the same value.
    /// </summary>
    /// <param name="value">The decoded value of the string. Must not be <see langword="null"/>.</param>
    /// <param name="isKey">Whether the scalar is a key.</param>
    /// <returns>
    ///     <see langword="true"/> when the text starts with a colon or a question mark, has a question mark, or ends
    ///     with a colon, or, for a key, has a colon: PyYAML reads the first two as errors or as a single pair, and
    ///     the colon at the end as a key, while the YAML 1.2 scanner of YamlDotNet reads plain text. A string with
    ///     such a text keeps its quotes, because removing them would change what a loader reads.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is <see langword="null"/>.</exception>
    public static bool IsAmbiguousInFlow(string value, bool isKey)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.Length > 0
            && (value[0] == ':' || value[^1] == ':' || value.Contains('?') || (isKey && value.Contains(':')));
    }

    /// <summary>
    ///     Determines whether every character of a text is one that a plain scalar may hold on a single line:
    ///     printable, not a tab, and not a line break.
    /// </summary>
    /// <param name="value">The text.</param>
    /// <returns><see langword="true"/> when no character is a control character, a tab, a line break, or one that YAML does not allow.</returns>
    private static bool IsPlainSafe(string value)
    {
        var rest = value.AsSpan();
        while (rest.Length > 0)
        {
            // A lone surrogate is not a character of the YAML character set
            if (Rune.DecodeFromUtf16(rest, out var rune, out var consumed) != System.Buffers.OperationStatus.Done)
            {
                return false;
            }

            // Printable characters of the YAML character set; a line break (U+2028, U+2029) and a tab do not qualify
            var code = rune.Value;
            var printable = code is (>= 0x20 and <= 0x7E)
                or (>= 0xA0 and <= 0xD7FF)
                or (>= 0xE000 and <= 0xFFFD)
                or (>= 0x10000 and <= 0x10FFFF);
            if (!printable || code is 0x2028 or 0x2029)
            {
                return false;
            }

            rest = rest[consumed..];
        }

        return true;
    }
}
