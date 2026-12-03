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

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     The <c>truthy</c> rule: forbids plain words that YAML loaders read as booleans, other than the allowed ones.
/// </summary>
/// <remarks>
///     <para>
///         YAML 1.1 loaders read <c>yes</c>, <c>no</c>, <c>on</c>, <c>off</c>, and the words <c>true</c> and
///         <c>false</c> in three spellings each (<c>true</c>, <c>True</c>, <c>TRUE</c>) as booleans, which
///         surprises authors who meant text. The option <c>allowed-values</c> (default <c>['true', 'false']</c>)
///         lists the words that are accepted; each item must be one of the 18 words. The option
///         <c>check-keys</c> (default <see langword="true"/>) says whether the keys of mappings are checked as
///         well as the values. The finding is <c>truthy value should be one of [...]</c> with the allowed words
///         in ordinal order, at the first character of the scalar.
///     </para>
///     <para>
///         Only plain scalars are checked: a quoted or block scalar is text, and a plain scalar after a tag
///         (<c>!!str yes</c>) has an explicit type. A document that starts with <c>%YAML 1.2</c> reads only the
///         spellings of <c>true</c> and <c>false</c> as booleans, so only those are checked in it; the
///         declaration ends at a document end marker. The rule checks the tokens that the YAML scanner read
///         before a failure, and only those that are followed by two more tokens. The rule instance is
///         immutable and safe for concurrent use; it is synchronous and cannot be canceled.
///     </para>
///     <para>
///         <see cref="FindValues"/> also gives, for each finding, the span of the scalar and the word that a fix
///         writes in its place: the first allowed word with the same meaning, in the order <c>true</c>,
///         <c>True</c>, <c>TRUE</c>, <c>yes</c>, <c>Yes</c>, <c>YES</c>, <c>on</c>, <c>On</c>, <c>ON</c> (the
///         same for false, no, and off), or the tagged scalar <c>!!bool true</c> (<c>!!bool false</c>) when no
///         allowed word has that meaning.
///     </para>
/// </remarks>
internal sealed class TruthyRule : IFixableRule
{
    /// <summary>
    ///     The words that YAML 1.1 reads as booleans, in the order that yamllint lists them.
    /// </summary>
    private static readonly string[] Words11 =
    [
        "YES", "Yes", "yes", "NO", "No", "no", "TRUE", "True", "true", "FALSE", "False", "false", "ON", "On", "on",
        "OFF", "Off", "off"
    ];

    /// <summary>
    ///     The words that YAML 1.2 reads as booleans.
    /// </summary>
    private static readonly string[] Words12 = ["TRUE", "True", "true", "FALSE", "False", "false"];

    /// <summary>
    ///     The words with the meaning true, in the order that a fix prefers them.
    /// </summary>
    private static readonly string[] TrueWords = ["true", "True", "TRUE", "yes", "Yes", "YES", "on", "On", "ON"];

    /// <summary>
    ///     The words with the meaning false, in the order that a fix prefers them.
    /// </summary>
    private static readonly string[] FalseWords = ["false", "False", "FALSE", "no", "No", "NO", "off", "Off", "OFF"];

    /// <summary>
    ///     The allowed words, as configured.
    /// </summary>
    private readonly IReadOnlyList<string> _allowed;

    /// <summary>
    ///     The text of the finding message, which lists the allowed words.
    /// </summary>
    private readonly string _message;

    /// <summary>
    ///     Whether the keys of mappings are checked.
    /// </summary>
    private readonly bool _checkKeys;

    /// <summary>
    ///     Initializes a new instance of the <see cref="TruthyRule"/> class.
    /// </summary>
    /// <param name="allowed">The allowed words.</param>
    /// <param name="checkKeys">Whether the keys of mappings are checked.</param>
    private TruthyRule(IReadOnlyList<string> allowed, bool checkKeys)
    {
        _allowed = allowed;
        _checkKeys = checkKeys;
        _message = "truthy value should be one of [" + string.Join(", ", allowed.Order(StringComparer.Ordinal)) + "]";
    }

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts the options
    ///     <c>allowed-values</c> and <c>check-keys</c>.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("truthy", options =>
    {
        var reader = new OptionReader(options, "allowed-values", "check-keys");
        var allowed = reader.ReadChoiceList("allowed-values", ["true", "false"], Words11);
        var checkKeys = reader.ReadBoolean("check-keys", true);
        return RuleCreation.FromReader(reader, () => new TruthyRule(allowed, checkKeys));
    }, RuleFixability.Full, FixSafety.Unsafe);

    /// <inheritdoc/>
    public string Id => "truthy";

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
        return AnalyzeScalars(document).Select(finding => finding.ToFix());
    }

    /// <inheritdoc/>
    public IEnumerable<RuleFinding> Check(SourceDocument document)
    {
        // Validate eagerly: an iterator method would only throw when the sequence is first enumerated
        ArgumentNullException.ThrowIfNull(document);
        return FindValues(document).Select(f => f.Finding);
    }

    /// <summary>
    ///     Finds the truthy words that are not allowed, each with the edit that a fix would make.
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
    ///     Finds the truthy words of the plain scalars of a document.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <returns>The findings in document order.</returns>
    private IEnumerable<ValueFinding> AnalyzeScalars(SourceDocument document)
    {
        foreach (var scalar in PlainScalarScanner.Scan(document))
        {
            if (scalar.FollowsTag || (!_checkKeys && scalar.IsKey))
            {
                continue;
            }

            var words = scalar.IsYaml12 ? Words12 : Words11;
            if (!words.Contains(scalar.Text, StringComparer.Ordinal) || _allowed.Contains(scalar.Text, StringComparer.Ordinal))
            {
                continue;
            }

            var token = scalar.Token;
            yield return new ValueFinding(
                new RuleFinding(token.Start.Line, token.Start.Column, _message),
                new ValueEdit(token.Start.Index, token.End.Index, Replacement(scalar)));
        }
    }

    /// <summary>
    ///     Chooses the text that replaces a truthy word without changing its meaning.
    /// </summary>
    /// <param name="scalar">The scalar with the word.</param>
    /// <returns>The first allowed word with the same meaning, or the tagged boolean when none is allowed.</returns>
    private string Replacement(PlainScalar scalar)
    {
        var isTrue = TrueWords.Contains(scalar.Text, StringComparer.Ordinal);
        var candidates = isTrue ? TrueWords : FalseWords;

        // In a YAML 1.2 document only the words true and false are booleans, so only they keep the meaning
        var limit = scalar.IsYaml12 ? 3 : candidates.Length;
        var chosen = candidates.Take(limit).FirstOrDefault(word => _allowed.Contains(word, StringComparer.Ordinal));
        return chosen ?? (isTrue ? "!!bool true" : "!!bool false");
    }
}
