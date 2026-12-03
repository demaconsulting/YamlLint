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
///     The <c>commas</c> rule: limits the spaces before and after the commas of flow collections.
/// </summary>
/// <remarks>
///     <para>
///         The option <c>max-spaces-before</c> (default 0) is the most characters allowed between an entry and the
///         comma after it, <c>min-spaces-after</c> (default 1) the fewest, and <c>max-spaces-after</c> (default 1)
///         the most between the comma and the next entry. Each is a whole number of at least -1, and -1 switches
///         that check off. The findings are <c>too many spaces before comma</c>, <c>too few spaces after comma</c>,
///         and <c>too many spaces after comma</c>. Too many are reported at the last space before the comma or the
///         next entry, too few at the next entry. Nothing is reported after a comma that ends its line. A comma that
///         starts its line is always reported as too many spaces before the comma, at the last character before it (column 1 at the
///         earliest), unless the limit is -1, whatever the limit is. A comma before a closing bracket or brace is
///         checked against that bracket or brace.
///     </para>
///     <para>
///         The rule checks the tokens of the document that the YAML scanner read before a failure, and only those
///         that are followed by two more tokens. The rule instance is immutable and safe for concurrent use; it is
///         synchronous and cannot be canceled.
///     </para>
///     <para>
///         The fix replaces a gap with the allowed number of spaces, and moves a comma that starts its line to the
///         end of the entry before it. A trailing comma that is directly followed by the closing bracket or brace
///         is removed, because a collection loads to the same data without it and the rules for braces and
///         brackets would not accept the space that the other fix would insert.
///     </para>
/// </remarks>
internal sealed class CommasRule : IFixableRule
{
    /// <summary>
    ///     The most characters allowed before a comma, or <see cref="TokenSpacing.Off"/>.
    /// </summary>
    private readonly int _maxBefore;

    /// <summary>
    ///     The fewest characters allowed after a comma, or <see cref="TokenSpacing.Off"/>.
    /// </summary>
    private readonly int _minAfter;

    /// <summary>
    ///     The most characters allowed after a comma, or <see cref="TokenSpacing.Off"/>.
    /// </summary>
    private readonly int _maxAfter;

    /// <summary>
    ///     Initializes a new instance of the <see cref="CommasRule"/> class.
    /// </summary>
    /// <param name="maxBefore">The most characters allowed before a comma, or -1.</param>
    /// <param name="minAfter">The fewest characters allowed after a comma, or -1.</param>
    /// <param name="maxAfter">The most characters allowed after a comma, or -1.</param>
    private CommasRule(int maxBefore, int minAfter, int maxAfter)
    {
        _maxBefore = maxBefore;
        _minAfter = minAfter;
        _maxAfter = maxAfter;
    }

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts the options
    ///     <c>max-spaces-before</c>, <c>min-spaces-after</c>, and <c>max-spaces-after</c>.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("commas", options =>
    {
        var reader = new OptionReader(options, "max-spaces-before", "min-spaces-after", "max-spaces-after");
        var maxBefore = reader.ReadInteger("max-spaces-before", 0, minimum: TokenSpacing.Off);
        var minAfter = reader.ReadInteger("min-spaces-after", 1, minimum: TokenSpacing.Off);
        var maxAfter = reader.ReadInteger("max-spaces-after", 1, minimum: TokenSpacing.Off);
        return RuleCreation.FromReader(reader, () => new CommasRule(maxBefore, minAfter, maxAfter));
    }, RuleFixability.Full);

    /// <inheritdoc/>
    public string Id => "commas";

    /// <inheritdoc/>
    public FixPhase Phase => FixPhase.Layout;

    /// <inheritdoc/>
    public DataRelaxation Relaxation => DataRelaxation.None;

    /// <inheritdoc/>
    public FixSafety Safety => FixSafety.Safe;

    /// <inheritdoc/>
    public IEnumerable<RuleFinding> Check(SourceDocument document)
    {
        // Validate eagerly: an iterator method would only throw when the sequence is first enumerated
        ArgumentNullException.ThrowIfNull(document);
        return AnalyzeTokens(document).Select(fix => fix.Finding);
    }

    /// <inheritdoc/>
    public IEnumerable<RuleFix> Analyze(SourceDocument document, FixContext context)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(context);
        return AnalyzeTokens(document);
    }

    /// <summary>
    ///     Finds the commas that have too many or too few spaces around them and the edits that fix the gaps.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <returns>The fixes in token order.</returns>
    private IEnumerable<RuleFix> AnalyzeTokens(SourceDocument document)
    {
        var stream = document.Tokens;
        for (var i = 0; i < stream.CheckedCount; i++)
        {
            var token = stream.Tokens[i];
            if (token.Kind != TokenKind.FlowEntry)
            {
                continue;
            }

            var previous = TokenSpacing.Previous(stream, i);
            if (previous is not null && previous.End.Line < token.Start.Line && _maxBefore != TokenSpacing.Off)
            {
                // A comma that starts its line is always too far from the entry before it, whatever the limit is;
                // the fix moves the comma to the end of that entry
                var finding = new RuleFinding(token.Start.Line, Math.Max(1, token.Start.Column - 1), "too many spaces before comma");
                yield return RuleFix.Of(
                    finding,
                    TextEdit.Insert(previous.End.Index, ","),
                    TextEdit.Delete(token.Start.Index, token.End.Index));
            }
            else
            {
                var before = previous is null
                    ? null
                    : TokenSpacing.Evaluate(document, previous, token, TokenSpacing.Off, _maxBefore, string.Empty, "too many spaces before comma");
                if (before is not null)
                {
                    yield return before.Value;
                }
            }

            var next = TokenSpacing.Next(stream, i);
            var after = next is null
                ? null
                : TokenSpacing.Evaluate(document, token, next, _minAfter, _maxAfter, "too few spaces after comma", "too many spaces after comma");
            if (after is not null)
            {
                // A trailing comma that touches the closing token cannot be satisfied together with the rules for
                // braces and brackets (one wants a space after it, the other forbids it), so the fix removes the
                // comma, which does not change what the collection loads to
                var closes = next?.Kind is TokenKind.FlowSequenceEnd or TokenKind.FlowMappingEnd;
                yield return closes && after.Value.IsFixable && after.Value.Finding.Message.StartsWith("too few", StringComparison.Ordinal)
                    ? RuleFix.Of(after.Value.Finding, TextEdit.Delete(token.Start.Index, token.End.Index))
                    : after.Value;
            }
        }
    }
}
