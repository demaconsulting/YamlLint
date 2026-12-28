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
///     The <c>empty-values</c> rule: forbids mapping and sequence entries that have no content and so load as null.
/// </summary>
/// <remarks>
///     <para>
///         Three options, each default <see langword="true"/>, choose where an empty value is forbidden:
///         <c>forbid-in-block-mappings</c> (<c>key:</c> with nothing after the colon, whatever follows),
///         <c>forbid-in-flow-mappings</c> (<c>{a: }</c> and <c>{a:, b: 1}</c>), and
///         <c>forbid-in-block-sequences</c> (a hyphen with nothing after it). The findings are
///         <c>empty value in block mapping</c>, <c>empty value in flow mapping</c>, and
///         <c>empty value in block sequence</c>. As in yamllint, they are reported on the line of the colon or
///         hyphen, at the column just after it.
///     </para>
///     <para>
///         A value is empty when the colon is directly followed by the next key or the end of the block mapping
///         (block), by a comma or the closing brace (flow), or when the hyphen is directly followed by another
///         hyphen, the next key, or the end of the block (sequence). A value that has only an anchor or a tag
///         (<c>key: !!null</c>) is not empty, and neither is an explicit null (<c>key: null</c>) or a nested
///         collection. The rule checks the tokens that the YAML scanner read before a failure, and only those
///         that are followed by two more tokens. The rule instance is immutable and safe for concurrent use; it
///         is synchronous and cannot be canceled. Readers differ on the colon of <c>{key:}</c>: some read it as part of
///         a plain key, and the others (the scanner of the YAML library among them) as the value indicator of an empty
///         value; the rule reports such a key as a key with an empty value, as yamllint does.
///     </para>
///     <para>
///         <see cref="FindValues"/> also gives, for each finding, the edit that a fix makes: the insertion of
///         <c> null</c> (a space and the word) at the offset just after the colon or hyphen, which gives the
///         same value and leaves the rest of the line, including a comment, as it is. The fix is not made for the
///         key of <c>{key:}</c>, where the colon directly follows the key and the closing brace directly follows the
///         colon: a loader that reads the key without the colon reads other data than one that does not.
///     </para>
/// </remarks>
internal sealed class EmptyValuesRule : IFixableRule
{
    /// <summary>
    ///     The text that a fix inserts after an indicator that has no content.
    /// </summary>
    private const string NullText = " null";

    /// <summary>
    ///     Whether empty values in block mappings are forbidden.
    /// </summary>
    private readonly bool _forbidBlockMappings;

    /// <summary>
    ///     Whether empty values in flow mappings are forbidden.
    /// </summary>
    private readonly bool _forbidFlowMappings;

    /// <summary>
    ///     Whether empty entries in block sequences are forbidden.
    /// </summary>
    private readonly bool _forbidBlockSequences;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmptyValuesRule"/> class.
    /// </summary>
    /// <param name="forbidBlockMappings">Whether empty values in block mappings are forbidden.</param>
    /// <param name="forbidFlowMappings">Whether empty values in flow mappings are forbidden.</param>
    /// <param name="forbidBlockSequences">Whether empty entries in block sequences are forbidden.</param>
    private EmptyValuesRule(bool forbidBlockMappings, bool forbidFlowMappings, bool forbidBlockSequences)
    {
        _forbidBlockMappings = forbidBlockMappings;
        _forbidFlowMappings = forbidFlowMappings;
        _forbidBlockSequences = forbidBlockSequences;
    }

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts the options
    ///     <c>forbid-in-block-mappings</c>, <c>forbid-in-flow-mappings</c>, and <c>forbid-in-block-sequences</c>.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("empty-values", options =>
    {
        var reader = new OptionReader(
            options,
            "forbid-in-block-mappings",
            "forbid-in-flow-mappings",
            "forbid-in-block-sequences");
        var forbidBlockMappings = reader.ReadBoolean("forbid-in-block-mappings", true);
        var forbidFlowMappings = reader.ReadBoolean("forbid-in-flow-mappings", true);
        var forbidBlockSequences = reader.ReadBoolean("forbid-in-block-sequences", true);
        return RuleCreation.FromReader(
            reader,
            () => new EmptyValuesRule(forbidBlockMappings, forbidFlowMappings, forbidBlockSequences));
    }, RuleFixability.Partial);

    /// <inheritdoc/>
    public string Id => "empty-values";

    /// <inheritdoc/>
    public FixPhase Phase => FixPhase.Content;

    /// <inheritdoc/>
    public DataRelaxation Relaxation => DataRelaxation.None;

    /// <inheritdoc/>
    public FixSafety Safety => FixSafety.Safe;

    /// <inheritdoc/>
    public IEnumerable<RuleFix> Analyze(SourceDocument document, FixContext context)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(context);

        // The scanner of the YAML library has split "{key:}" into the key and the value indicator, as YAML 1.2 does, and
        // PyYAML does too; the readers that yamllint has been used with before did not, and read the colon as a part of
        // the key. A loader that reads the key without the colon reads other data than one that does not, so the null
        // is not written there
        var tokens = document.Tokens.Tokens;
        var scalarEnds = tokens
            .Where(token => token.Kind == TokenKind.Scalar)
            .Select(token => token.End.Index)
            .ToHashSet();
        var adjacentColonEnds = new HashSet<int>();
        for (var i = 1; i + 1 < tokens.Count; i++)
        {
            if (tokens[i].Kind == TokenKind.Value
                && tokens[i + 1].Kind == TokenKind.FlowMappingEnd
                && tokens[i + 1].Start.Index == tokens[i].End.Index
                && tokens[i - 1] is { Kind: TokenKind.Scalar, ScalarStyle: TokenScalarStyle.Plain }
                && tokens[i - 1].End.Index == tokens[i].Start.Index)
            {
                adjacentColonEnds.Add(tokens[i].End.Index);
            }
        }

        return FindValues(document).Select(finding =>
            finding.Edit is { } edit && (scalarEnds.Contains(edit.StartIndex) || adjacentColonEnds.Contains(edit.StartIndex))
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
    ///     Finds the empty values that are forbidden, each with the edit that a fix would make.
    /// </summary>
    /// <param name="document">The document to check. Must not be <see langword="null"/>.</param>
    /// <returns>The findings in document order, each with the insertion of the null.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is <see langword="null"/>.</exception>
    public IEnumerable<ValueFinding> FindValues(SourceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return AnalyzeTokens(document);
    }

    /// <summary>
    ///     Finds the indicators that have no content after them.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <returns>The findings in token order.</returns>
    private IEnumerable<ValueFinding> AnalyzeTokens(SourceDocument document)
    {
        var stream = document.Tokens;
        for (var i = 0; i < stream.CheckedCount; i++)
        {
            var token = stream.Tokens[i];
            if (i + 1 >= stream.Tokens.Count)
            {
                continue;
            }

            var next = stream.Tokens[i + 1].Kind;

            // The scanner reads the colon of "{key:}" as the last character of a plain key. YAML loaders read it
            // as the value indicator of an empty value, so it is treated as one here.
            if (_forbidFlowMappings && next == TokenKind.FlowMappingEnd && IsKeyWithColon(document.Text, token))
            {
                yield return Finding(token.End, "empty value in flow mapping");
                continue;
            }

            if (token.Kind is not (TokenKind.Value or TokenKind.BlockEntry))
            {
                continue;
            }

            string? message = null;
            if (token.Kind == TokenKind.Value)
            {
                if (_forbidBlockMappings && next is TokenKind.Key or TokenKind.BlockEnd)
                {
                    message = "empty value in block mapping";
                }
                else if (_forbidFlowMappings && next is TokenKind.FlowEntry or TokenKind.FlowMappingEnd)
                {
                    message = "empty value in flow mapping";
                }
            }
            else if (_forbidBlockSequences && next is TokenKind.Key or TokenKind.BlockEnd or TokenKind.BlockEntry)
            {
                message = "empty value in block sequence";
            }

            if (message is not null)
            {
                yield return Finding(token.End, message);
            }
        }
    }

    /// <summary>
    ///     Determines whether a token is a plain scalar that ends with a colon after at least one other character.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="token">The token.</param>
    /// <returns><see langword="true"/> for the plain key of an empty flow mapping value that the scanner did not split.</returns>
    private static bool IsKeyWithColon(string text, SourceToken token) =>
        token is { Kind: TokenKind.Scalar, ScalarStyle: TokenScalarStyle.Plain }
        && token.End.Index - token.Start.Index > 1
        && text[token.End.Index - 1] == ':';

    /// <summary>
    ///     Builds a finding at the end of an indicator.
    /// </summary>
    /// <param name="end">The position just after the indicator.</param>
    /// <param name="message">The message of the finding.</param>
    /// <returns>The finding with the insertion of the null.</returns>
    private static ValueFinding Finding(SourcePosition end, string message) =>
        new(new RuleFinding(end.Line, end.Column, message), new ValueEdit(end.Index, end.Index, NullText));
}
