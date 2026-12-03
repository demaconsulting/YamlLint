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

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     The <c>octal-values</c> rule: forbids plain numbers that YAML loaders may read as octal numbers.
/// </summary>
/// <remarks>
///     <para>
///         A number that starts with <c>0</c> and has only the digits 0 to 7 (<c>010</c>) is an octal number
///         in YAML 1.1, so a code such as <c>010</c> silently becomes 8. A number that starts with <c>0o</c>
///         (<c>0o10</c>) is an octal number in YAML 1.2. The option <c>forbid-implicit-octal</c> (default
///         <see langword="true"/>) forbids the first form and <c>forbid-explicit-octal</c> (default
///         <see langword="true"/>) the second. The findings are <c>forbidden implicit octal value "010"</c> and
///         <c>forbidden explicit octal value "0o10"</c>. As in yamllint, they are reported on the line where
///         the scalar starts, at the column just after its last character.
///     </para>
///     <para>
///         Only plain scalars are checked: a quoted scalar is text, and a plain scalar after a tag
///         (<c>!!str 010</c>) has an explicit type. A number with a sign, an underscore, or a digit of 8 or 9
///         is not reported. The rule checks the tokens that the YAML scanner read before a failure, and only
///         those that are followed by two more tokens. The rule instance is immutable and safe for concurrent
///         use; it is synchronous and cannot be canceled.
///     </para>
///     <para>
///         <see cref="FindValues"/> also gives, for each finding, the span of the scalar and the text that a fix
///         writes in its place, which keeps the value that the document has under YAML 1.1: <c>010</c> becomes
///         the decimal number <c>8</c>; <c>0o10</c>, which YAML 1.1 reads as text, becomes the single-quoted
///         scalar <c>'0o10'</c>. In a document that declares YAML 1.2 with <c>%YAML 1.2</c> the value is the
///         one of YAML 1.2: <c>010</c> becomes <c>10</c> (leading zeros removed) and <c>0o10</c> becomes
///         <c>8</c>. The fix is made only where that value is the value that the document has under YAML 1.1, so a
///         number in a document that declares YAML 1.2 has no fix.
///     </para>
/// </remarks>
internal sealed class OctalValuesRule : IFixableRule
{
    /// <summary>
    ///     The prefix of an explicit octal number.
    /// </summary>
    private const string ExplicitPrefix = "0o";

    /// <summary>
    ///     Whether numbers that start with <c>0</c> are forbidden.
    /// </summary>
    private readonly bool _forbidImplicit;

    /// <summary>
    ///     Whether numbers that start with <c>0o</c> are forbidden.
    /// </summary>
    private readonly bool _forbidExplicit;

    /// <summary>
    ///     Initializes a new instance of the <see cref="OctalValuesRule"/> class.
    /// </summary>
    /// <param name="forbidImplicit">Whether numbers that start with <c>0</c> are forbidden.</param>
    /// <param name="forbidExplicit">Whether numbers that start with <c>0o</c> are forbidden.</param>
    private OctalValuesRule(bool forbidImplicit, bool forbidExplicit)
    {
        _forbidImplicit = forbidImplicit;
        _forbidExplicit = forbidExplicit;
    }

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts the options
    ///     <c>forbid-implicit-octal</c> and <c>forbid-explicit-octal</c>.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("octal-values", options =>
    {
        var reader = new OptionReader(options, "forbid-implicit-octal", "forbid-explicit-octal");
        var forbidImplicit = reader.ReadBoolean("forbid-implicit-octal", true);
        var forbidExplicit = reader.ReadBoolean("forbid-explicit-octal", true);
        return RuleCreation.FromReader(reader, () => new OctalValuesRule(forbidImplicit, forbidExplicit));
    }, RuleFixability.Partial, FixSafety.Unsafe);

    /// <inheritdoc/>
    public string Id => "octal-values";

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

        // The fix keeps the value that the document has under YAML 1.1, which the data check compares; in a document
        // that declares YAML 1.2 the number has another value, and no fix keeps it
        return FindValues(document).Select(finding =>
            finding.Edit is { } edit
            && !string.Equals(
                LoadedValue(edit.Replacement),
                ScalarResolver.Canonical(document.Text[edit.StartIndex..edit.EndIndex]),
                StringComparison.Ordinal)
                ? new ValueFinding(finding.Finding, null).ToFix()
                : finding.ToFix());
    }

    /// <summary>
    ///     Gets the canonical value that a replacement loads to under YAML 1.1.
    /// </summary>
    /// <param name="replacement">The replacement: a plain number or a single-quoted text.</param>
    /// <returns>The canonical form of <see cref="ScalarResolver"/>.</returns>
    private static string LoadedValue(string replacement) =>
        replacement.StartsWith('\'') ? "str:" + replacement[1..^1] : ScalarResolver.Canonical(replacement);

    /// <inheritdoc/>
    public IEnumerable<RuleFinding> Check(SourceDocument document)
    {
        // Validate eagerly: an iterator method would only throw when the sequence is first enumerated
        ArgumentNullException.ThrowIfNull(document);
        return FindValues(document).Select(f => f.Finding);
    }

    /// <summary>
    ///     Finds the octal numbers that are forbidden, each with the edit that a fix would make.
    /// </summary>
    /// <param name="document">The document to check. Must not be <see langword="null"/>.</param>
    /// <returns>The findings in document order, each with the span of the scalar and its replacement.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is <see langword="null"/>.</exception>
    public IEnumerable<ValueFinding> FindValues(SourceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return AnalyzeScalars(document);
    }

    /// <summary>
    ///     Finds the octal numbers among the plain scalars of a document.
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
            if (_forbidImplicit && IsImplicitOctal(text))
            {
                yield return Finding(scalar, $"forbidden implicit octal value \"{text}\"", ImplicitReplacement(scalar));
            }

            if (_forbidExplicit && IsExplicitOctal(text))
            {
                yield return Finding(scalar, $"forbidden explicit octal value \"{text}\"", ExplicitReplacement(scalar));
            }
        }
    }

    /// <summary>
    ///     Builds a finding at the end of a scalar.
    /// </summary>
    /// <param name="scalar">The scalar.</param>
    /// <param name="message">The message of the finding.</param>
    /// <param name="replacement">The text that a fix writes in place of the scalar.</param>
    /// <returns>The finding with its edit.</returns>
    private static ValueFinding Finding(PlainScalar scalar, string message, string replacement)
    {
        var token = scalar.Token;
        return new ValueFinding(
            new RuleFinding(token.Start.Line, token.End.Column, message),
            new ValueEdit(token.Start.Index, token.End.Index, replacement));
    }

    /// <summary>
    ///     Determines whether a text is a zero followed by one or more octal digits.
    /// </summary>
    /// <param name="text">The text of the scalar.</param>
    /// <returns><see langword="true"/> for text such as <c>010</c> or <c>00</c>.</returns>
    private static bool IsImplicitOctal(string text) =>
        text.Length > 1 && text[0] == '0' && AllOctalDigits(text.AsSpan(1));

    /// <summary>
    ///     Determines whether a text is <c>0o</c> followed by one or more octal digits.
    /// </summary>
    /// <param name="text">The text of the scalar.</param>
    /// <returns><see langword="true"/> for text such as <c>0o10</c>.</returns>
    private static bool IsExplicitOctal(string text) =>
        text.Length > ExplicitPrefix.Length
        && text.StartsWith(ExplicitPrefix, StringComparison.Ordinal)
        && AllOctalDigits(text.AsSpan(ExplicitPrefix.Length));

    /// <summary>
    ///     Determines whether every character of a text is one of the digits 0 to 7.
    /// </summary>
    /// <param name="digits">The text; not empty.</param>
    /// <returns><see langword="true"/> when the text has only the digits 0 to 7.</returns>
    private static bool AllOctalDigits(ReadOnlySpan<char> digits)
    {
        foreach (var c in digits)
        {
            if (c is < '0' or > '7')
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    ///     Chooses the text that replaces an implicit octal number without changing its value.
    /// </summary>
    /// <param name="scalar">The scalar.</param>
    /// <returns>The decimal value of the octal number; the digits without leading zeros in a YAML 1.2 document.</returns>
    private static string ImplicitReplacement(PlainScalar scalar)
    {
        if (!scalar.IsYaml12)
        {
            return OctalToDecimal(scalar.Text);
        }

        var trimmed = scalar.Text.TrimStart('0');
        return trimmed.Length == 0 ? "0" : trimmed;
    }

    /// <summary>
    ///     Chooses the text that replaces an explicit octal number without changing its value.
    /// </summary>
    /// <param name="scalar">The scalar.</param>
    /// <returns>The decimal value in a YAML 1.2 document; otherwise the single-quoted text, which YAML 1.1 reads.</returns>
    private static string ExplicitReplacement(PlainScalar scalar) =>
        scalar.IsYaml12 ? OctalToDecimal(scalar.Text[ExplicitPrefix.Length..]) : $"'{scalar.Text}'";

    /// <summary>
    ///     Converts octal digits to the decimal number that they stand for.
    /// </summary>
    /// <param name="digits">The octal digits, which may start with zeros.</param>
    /// <returns>The decimal number, without a limit on its size.</returns>
    private static string OctalToDecimal(string digits)
    {
        var value = BigInteger.Zero;
        foreach (var c in digits)
        {
            value = (value * 8) + (c - '0');
        }

        return value.ToString(CultureInfo.InvariantCulture);
    }
}
