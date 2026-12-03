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
using System.Numerics;
using System.Text.RegularExpressions;

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     Resolves a plain scalar the way a YAML 1.1 loader does, so that two spellings of one value compare equal
///     and two values that load differently do not.
/// </summary>
/// <remarks>
///     <para>
///         The resolution follows the implicit types that yamllint's loader (PyYAML) knows: null, boolean
///         (<c>yes</c>, <c>no</c>, <c>true</c>, <c>false</c>, <c>on</c>, <c>off</c> in their three spellings),
///         integer (decimal, binary, octal, hexadecimal, sexagesimal, with underscores), floating point
///         (including sexagesimal, <c>.inf</c>, and <c>.nan</c>), timestamp, and string. The result is a canonical
///         text that starts with the type, such as <c>int:8</c> for both <c>010</c> and <c>8</c> and
///         <c>bool:true</c> for <c>yes</c> and <c>True</c>; it is meant to be compared, not shown.
///     </para>
///     <para>
///         The class is static, stateless, and safe for concurrent use.
///     </para>
/// </remarks>
internal static partial class ScalarResolver
{
    /// <summary>
    ///     The characters that mark the digits of a sexagesimal number.
    /// </summary>
    private const char SexagesimalSeparator = ':';

    /// <summary>
    ///     Gets the canonical form of a plain scalar.
    /// </summary>
    /// <param name="value">The text of the scalar. Must not be <see langword="null"/>.</param>
    /// <returns>The canonical form, which differs for values that a loader returns differently.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is <see langword="null"/>.</exception>
    public static string Canonical(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value is "" or "~" or "null" or "Null" or "NULL")
        {
            return "null";
        }

        if (BooleanPattern().IsMatch(value))
        {
            return value.ToLowerInvariant() is "yes" or "true" or "on" ? "bool:true" : "bool:false";
        }

        if (IntegerPattern().IsMatch(value) && TryParseInteger(value, out var number))
        {
            return "int:" + number.ToString(CultureInfo.InvariantCulture);
        }

        if (FloatPattern().IsMatch(value))
        {
            return "float:" + ParseFloat(value);
        }

        if (TimestampPattern().IsMatch(value))
        {
            return "timestamp:" + value;
        }

        return value == "<<" ? "merge" : "str:" + value;
    }

    /// <summary>
    ///     Gets the canonical form of a plain scalar under the core schema of YAML 1.2.
    /// </summary>
    /// <param name="value">The text of the scalar. Must not be <see langword="null"/>.</param>
    /// <returns>
    ///     The canonical form, in the same notation as <see cref="Canonical"/>. In YAML 1.2 only <c>true</c> and
    ///     <c>false</c> (in three spellings) are booleans, an integer is decimal, <c>0o</c> octal, or <c>0x</c>
    ///     hexadecimal, a number has no underscores, no sexagesimal form, and no leading-zero octal, and there are no
    ///     timestamps; so <c>yes</c>, <c>0755</c>, and <c>1_000</c> are text or decimal numbers here.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is <see langword="null"/>.</exception>
    public static string CanonicalYaml12(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value is "" or "~" or "null" or "Null" or "NULL")
        {
            return "null";
        }

        if (value is "true" or "True" or "TRUE")
        {
            return "bool:true";
        }

        if (value is "false" or "False" or "FALSE")
        {
            return "bool:false";
        }

        if (Yaml12IntegerPattern().IsMatch(value) && TryParseYaml12Integer(value, out var number))
        {
            return "int:" + number.ToString(CultureInfo.InvariantCulture);
        }

        if (Yaml12FloatPattern().IsMatch(value))
        {
            return "float:" + ParseFloat(value);
        }

        return value == "<<" ? "merge" : "str:" + value;
    }

    /// <summary>
    ///     Matches the integer spellings of the YAML 1.2 core schema.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^(?:[-+]?[0-9]+|0o[0-7]+|0x[0-9a-fA-F]+)\z", RegexOptions.CultureInvariant)]
    private static partial Regex Yaml12IntegerPattern();

    /// <summary>
    ///     Matches the floating point spellings of the YAML 1.2 core schema.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^(?:[-+]?(?:\.[0-9]+|[0-9]+(?:\.[0-9]*)?)(?:[eE][-+]?[0-9]+)?|[-+]?\.(?:inf|Inf|INF)|\.(?:nan|NaN|NAN))\z", RegexOptions.CultureInvariant)]
    private static partial Regex Yaml12FloatPattern();

    /// <summary>
    ///     Parses a text that <see cref="Yaml12IntegerPattern"/> matched.
    /// </summary>
    /// <param name="value">The text.</param>
    /// <param name="number">The integer value, of any size, when the parse succeeded.</param>
    /// <returns><see langword="true"/> when the text was read; otherwise, <see langword="false"/>, and never an exception.</returns>
    private static bool TryParseYaml12Integer(string value, out BigInteger number)
    {
        // The hexadecimal and octal spellings are unsigned in the core schema
        if (value.StartsWith("0x", StringComparison.Ordinal))
        {
            return BigInteger.TryParse("0" + value[2..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out number);
        }

        if (value.StartsWith("0o", StringComparison.Ordinal))
        {
            number = value[2..].Aggregate(BigInteger.Zero, (sum, digit) => (sum * 8) + (digit - '0'));
            return true;
        }

        return BigInteger.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number);
    }

    /// <summary>
    ///     Matches the boolean spellings of YAML 1.1.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^(?:yes|Yes|YES|no|No|NO|true|True|TRUE|false|False|FALSE|on|On|ON|off|Off|OFF)\z", RegexOptions.CultureInvariant)]
    private static partial Regex BooleanPattern();

    /// <summary>
    ///     Matches the integer spellings of YAML 1.1.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^(?:[-+]?0b[0-1_]+|[-+]?0[0-7_]+|[-+]?(?:0|[1-9][0-9_]*)|[-+]?0x[0-9a-fA-F_]+|[-+]?[1-9][0-9_]*(?::[0-5]?[0-9])+)\z", RegexOptions.CultureInvariant)]
    private static partial Regex IntegerPattern();

    /// <summary>
    ///     Matches the floating point spellings of YAML 1.1.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^(?:[-+]?(?:[0-9][0-9_]*)\.[0-9_]*(?:[eE][-+][0-9]+)?|\.[0-9][0-9_]*(?:[eE][-+][0-9]+)?|[-+]?[0-9][0-9_]*(?::[0-5]?[0-9])+\.[0-9_]*|[-+]?\.(?:inf|Inf|INF)|\.(?:nan|NaN|NAN))\z", RegexOptions.CultureInvariant)]
    private static partial Regex FloatPattern();

    /// <summary>
    ///     Matches the timestamp spellings of YAML 1.1.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^(?:[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]|[0-9][0-9][0-9][0-9]-[0-9][0-9]?-[0-9][0-9]?(?:[Tt]|[ \t]+)[0-9][0-9]?:[0-9][0-9]:[0-9][0-9](?:\.[0-9]*)?(?:[ \t]*(?:Z|[-+][0-9][0-9]?(?::[0-9][0-9])?))?)\z", RegexOptions.CultureInvariant)]
    private static partial Regex TimestampPattern();

    /// <summary>
    ///     Parses a text that <see cref="IntegerPattern"/> matched.
    /// </summary>
    /// <param name="value">The text.</param>
    /// <param name="number">The integer value, of any size, when the parse succeeded.</param>
    /// <returns><see langword="true"/> when the text was read; otherwise, <see langword="false"/>, and never an exception.</returns>
    private static bool TryParseInteger(string value, out BigInteger number)
    {
        var text = value.Replace("_", string.Empty, StringComparison.Ordinal);
        var negative = text.StartsWith('-');
        if (text.StartsWith('-') || text.StartsWith('+'))
        {
            text = text[1..];
        }

        BigInteger magnitude;
        var parsed = true;
        if (text.Contains(SexagesimalSeparator, StringComparison.Ordinal))
        {
            magnitude = BigInteger.Zero;
            foreach (var part in text.Split(SexagesimalSeparator))
            {
                parsed &= BigInteger.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var digits);
                magnitude = (magnitude * 60) + digits;
            }
        }
        else if (text.StartsWith("0x", StringComparison.Ordinal))
        {
            parsed = BigInteger.TryParse("0" + text[2..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out magnitude);
        }
        else if (text.StartsWith("0b", StringComparison.Ordinal))
        {
            magnitude = text[2..].Aggregate(BigInteger.Zero, (sum, digit) => (sum * 2) + (digit - '0'));
        }
        else if (text.Length > 1 && text[0] == '0')
        {
            magnitude = text[1..].Aggregate(BigInteger.Zero, (sum, digit) => (sum * 8) + (digit - '0'));
        }
        else
        {
            parsed = BigInteger.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out magnitude);
        }

        number = negative ? -magnitude : magnitude;
        return parsed;
    }

    /// <summary>
    ///     Parses a text that <see cref="FloatPattern"/> matched.
    /// </summary>
    /// <param name="value">The text.</param>
    /// <returns>A canonical text of the floating point value.</returns>
    private static string ParseFloat(string value)
    {
        var text = value.Replace("_", string.Empty, StringComparison.Ordinal);
        if (text.EndsWith("nan", StringComparison.OrdinalIgnoreCase))
        {
            return "nan";
        }

        if (text.EndsWith("inf", StringComparison.OrdinalIgnoreCase))
        {
            return text.StartsWith('-') ? "-inf" : "inf";
        }

        var negative = text.StartsWith('-');
        if (negative || text.StartsWith('+'))
        {
            text = text[1..];
        }

        double number;
        if (text.Contains(SexagesimalSeparator, StringComparison.Ordinal))
        {
            // The last part may carry the fraction
            var parts = text.Split(SexagesimalSeparator);
            number = 0;
            foreach (var part in parts)
            {
                if (!double.TryParse(part.EndsWith('.') ? part + "0" : part, NumberStyles.Float, CultureInfo.InvariantCulture, out var digit))
                {
                    return "text:" + value;
                }

                number = (number * 60) + digit;
            }
        }
        else if (!double.TryParse(text.EndsWith('.') ? text + "0" : text, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
        {
            // A spelling that .NET cannot read compares by its text
            return "text:" + value;
        }

        return (negative ? -number : number).ToString("R", CultureInfo.InvariantCulture);
    }
}
