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
using System.Text.RegularExpressions;

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     The <c>float-values</c> rule: limits the forms of floating-point numbers that a document may use.
/// </summary>
/// <remarks>
///     <para>
///         Four options, each default <see langword="false"/>, forbid a form: <c>require-numeral-before-decimal</c>
///         forbids a decimal that starts with the point (<c>.5</c>), <c>forbid-scientific-notation</c> forbids
///         an exponent (<c>10e-6</c>), <c>forbid-nan</c> forbids <c>.nan</c>, <c>.NaN</c>, and <c>.NAN</c>, and
///         <c>forbid-inf</c> forbids <c>.inf</c>, <c>.Inf</c>, and <c>.INF</c> with an optional sign. The
///         findings are <c>forbidden not a number value ".NaN"</c>, <c>forbidden infinite value ".inf"</c>,
///         <c>forbidden scientific notation "10e-6"</c>, and <c>forbidden decimal missing 0 prefix ".5"</c>,
///         in this order for one scalar, at the first character of the scalar.
///     </para>
///     <para>
///         Only plain scalars are checked: a quoted scalar is text, and a plain scalar after a tag
///         (<c>!!str .5</c>) has an explicit type. The rule checks the tokens that the YAML scanner read
///         before a failure, and only those that are followed by two more tokens. The rule instance is
///         immutable and safe for concurrent use; it is synchronous and cannot be canceled.
///     </para>
///     <para>
///         <see cref="FindValues"/> also gives, for each finding, the span of the scalar and the text that a fix
///         writes in its place. The text is the same for all findings of one scalar and applies every enabled
///         option: a missing zero is put before the point (<c>.5</c> becomes <c>0.5</c>), and an exponent is
///         written out as a plain decimal with the same value and at least one digit after the point
///         (<c>10e-6</c> becomes <c>0.00001</c>, <c>1e3</c> becomes <c>1000.0</c>). A scientific number whose
///         exponent is above 1000 or below -1000 is not written out and has no edit. A forbidden NaN or infinite
///         value has no edit, because no other spelling keeps the value. YAML 1.1 loaders read some of these
///         scientific numbers (those without a point, or without a sign in the exponent) and a signed decimal that
///         starts with the point as text, so the fix is made only when the new spelling loads as the same value
///         under YAML 1.1; the other findings stay without a fix.
///     </para>
/// </remarks>
internal sealed partial class FloatValuesRule : IFixableRule
{
    /// <summary>
    ///     The most digits that the exponent of a written-out number may move the point.
    /// </summary>
    private const int MaxShift = 1000;

    /// <summary>
    ///     Whether a decimal must start with a digit.
    /// </summary>
    private readonly bool _requireNumeral;

    /// <summary>
    ///     Whether an exponent is forbidden.
    /// </summary>
    private readonly bool _forbidScientific;

    /// <summary>
    ///     Whether not-a-number values are forbidden.
    /// </summary>
    private readonly bool _forbidNan;

    /// <summary>
    ///     Whether infinite values are forbidden.
    /// </summary>
    private readonly bool _forbidInf;

    /// <summary>
    ///     Initializes a new instance of the <see cref="FloatValuesRule"/> class.
    /// </summary>
    /// <param name="requireNumeral">Whether a decimal must start with a digit.</param>
    /// <param name="forbidScientific">Whether an exponent is forbidden.</param>
    /// <param name="forbidNan">Whether not-a-number values are forbidden.</param>
    /// <param name="forbidInf">Whether infinite values are forbidden.</param>
    private FloatValuesRule(bool requireNumeral, bool forbidScientific, bool forbidNan, bool forbidInf)
    {
        _requireNumeral = requireNumeral;
        _forbidScientific = forbidScientific;
        _forbidNan = forbidNan;
        _forbidInf = forbidInf;
    }

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts the options
    ///     <c>require-numeral-before-decimal</c>, <c>forbid-scientific-notation</c>, <c>forbid-nan</c>, and
    ///     <c>forbid-inf</c>.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("float-values", options =>
    {
        var reader = new OptionReader(
            options,
            "require-numeral-before-decimal",
            "forbid-scientific-notation",
            "forbid-nan",
            "forbid-inf");
        var requireNumeral = reader.ReadBoolean("require-numeral-before-decimal", false);
        var forbidScientific = reader.ReadBoolean("forbid-scientific-notation", false);
        var forbidNan = reader.ReadBoolean("forbid-nan", false);
        var forbidInf = reader.ReadBoolean("forbid-inf", false);
        return RuleCreation.FromReader(
            reader,
            () => new FloatValuesRule(requireNumeral, forbidScientific, forbidNan, forbidInf));
    }, RuleFixability.Partial, FixSafety.Unsafe);

    /// <inheritdoc/>
    public string Id => "float-values";

    /// <inheritdoc/>
    public FixPhase Phase => FixPhase.Content;

    /// <inheritdoc/>
    public DataRelaxation Relaxation => DataRelaxation.Yaml12Values;

    /// <inheritdoc/>
    public FixSafety Safety => FixSafety.Unsafe;

    /// <inheritdoc/>
    public IEnumerable<RuleFix> Analyze(SourceDocument document, FixContext context)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(context);

        // A number is written out only when the new spelling loads as the same value under YAML 1.1: 1e3 is text
        // there, and 1000.0 is a number
        return FindValues(document).Select(finding =>
            finding.Edit is { } edit
            && !string.Equals(
                ScalarResolver.Canonical(edit.Replacement),
                ScalarResolver.Canonical(document.Text[edit.StartIndex..edit.EndIndex]),
                StringComparison.Ordinal)
                ? new ValueFinding(finding.Finding, null).ToFix()
                : finding.ToFix());
    }

    /// <inheritdoc/>
    public IEnumerable<RuleFinding> Check(SourceDocument document)
    {
        // Validate eagerly: an iterator method would only throw when the sequence is first enumerated
        ArgumentNullException.ThrowIfNull(document);
        return FindValues(document).Select(f => f.Finding);
    }

    /// <summary>
    ///     Finds the floating-point numbers that are forbidden, each with the edit that a fix would make.
    /// </summary>
    /// <param name="document">The document to check. Must not be <see langword="null"/>.</param>
    /// <returns>The findings in document order, each with the span of the scalar and its replacement, if any.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is <see langword="null"/>.</exception>
    public IEnumerable<ValueFinding> FindValues(SourceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return AnalyzeScalars(document);
    }

    /// <summary>
    ///     Matches the not-a-number words.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^(\.nan|\.NaN|\.NAN)\z", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex NanPattern();

    /// <summary>
    ///     Matches the infinite words with an optional sign.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"^[-+]?(\.inf|\.Inf|\.INF)\z", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex InfPattern();

    /// <summary>
    ///     Matches a number with an exponent and captures its parts.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(
        @"^(?<sign>[-+]?)(?:\.(?<frac>[0-9]+)|(?<int>[0-9]+)(?:\.(?<frac>[0-9]*))?)(?:[eE](?<exp>[-+]?[0-9]+))\z",
        RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex ScientificPattern();

    /// <summary>
    ///     Matches a decimal that starts with the point, with an optional exponent, and captures its parts.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(
        @"^(?<sign>[-+]?)(?<rest>\.[0-9]+(?:[eE][-+]?[0-9]+)?)\z",
        RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex MissingNumeralPattern();

    /// <summary>
    ///     Finds the forbidden numbers among the plain scalars of a document.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <returns>The findings in document order.</returns>
    private IEnumerable<ValueFinding> AnalyzeScalars(SourceDocument document)
    {
        foreach (var scalar in PlainScalarScanner.Scan(document))
        {
            if (scalar.FollowsTag)
            {
                continue;
            }

            var text = scalar.Text;
            var token = scalar.Token;
            if (_forbidNan && NanPattern().IsMatch(text))
            {
                yield return Finding(token, $"forbidden not a number value \"{text}\"", null);
            }

            if (_forbidInf && InfPattern().IsMatch(text))
            {
                yield return Finding(token, $"forbidden infinite value \"{text}\"", null);
            }

            var scientific = _forbidScientific && ScientificPattern().IsMatch(text);
            var missing = _requireNumeral && MissingNumeralPattern().IsMatch(text);
            if (!scientific && !missing)
            {
                continue;
            }

            // Both findings of one scalar share one edit that applies every enabled option
            var replacement = Rewrite(text);
            var edit = replacement is null ? (ValueEdit?)null : new ValueEdit(token.Start.Index, token.End.Index, replacement);
            if (scientific)
            {
                yield return Finding(token, $"forbidden scientific notation \"{text}\"", edit);
            }

            if (missing)
            {
                yield return Finding(token, $"forbidden decimal missing 0 prefix \"{text}\"", edit);
            }
        }
    }

    /// <summary>
    ///     Builds a finding at the start of a scalar.
    /// </summary>
    /// <param name="token">The scalar token.</param>
    /// <param name="message">The message of the finding.</param>
    /// <param name="edit">The edit that removes the finding, or <see langword="null"/>.</param>
    /// <returns>The finding with its edit.</returns>
    private static ValueFinding Finding(SourceToken token, string message, ValueEdit? edit) =>
        new(new RuleFinding(token.Start.Line, token.Start.Column, message), edit);

    /// <summary>
    ///     Rewrites a number in the form that the enabled options allow.
    /// </summary>
    /// <param name="text">The text of the number.</param>
    /// <returns>The new text, or <see langword="null"/> when the number cannot be written out.</returns>
    private string? Rewrite(string text)
    {
        var scientific = ScientificPattern().Match(text);
        if (_forbidScientific && scientific.Success)
        {
            return WriteOut(scientific);
        }

        // Only the missing zero is left: put it between the sign and the point
        var missing = MissingNumeralPattern().Match(text);
        return missing.Success ? missing.Groups["sign"].Value + "0" + missing.Groups["rest"].Value : text;
    }

    /// <summary>
    ///     Writes a number with an exponent as a plain decimal with the same value.
    /// </summary>
    /// <param name="match">The match of <see cref="ScientificPattern"/>.</param>
    /// <returns>The decimal, which has a digit before the point and at least one after it; <see langword="null"/> for an exponent that is too large.</returns>
    private static string? WriteOut(Match match)
    {
        var integer = match.Groups["int"].Value;
        var fraction = match.Groups["frac"].Value;
        if (!int.TryParse(match.Groups["exp"].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var exponent)
            || Math.Abs(exponent) > MaxShift)
        {
            return null;
        }

        // The digits of the number, and how many of them stand before the point
        var digits = integer + fraction;
        var point = integer.Length + exponent;
        string before;
        string after;
        if (point <= 0)
        {
            before = "0";
            after = new string('0', -point) + digits;
        }
        else if (point >= digits.Length)
        {
            before = digits + new string('0', point - digits.Length);
            after = string.Empty;
        }
        else
        {
            before = digits[..point];
            after = digits[point..];
        }

        // Keep one digit on each side of the point and drop the zeros that do not count
        before = before.TrimStart('0');
        after = after.TrimEnd('0');
        var builder = new StringBuilder(match.Groups["sign"].Value);
        builder.Append(before.Length == 0 ? "0" : before).Append('.').Append(after.Length == 0 ? "0" : after);
        return builder.ToString();
    }
}
