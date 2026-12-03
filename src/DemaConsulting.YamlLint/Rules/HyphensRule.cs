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
///     The <c>hyphens</c> rule: limits the spaces after the hyphen of a block sequence entry.
/// </summary>
/// <remarks>
///     <para>
///         The option <c>max-spaces-after</c> (default 1) is the most characters allowed between the hyphen and
///         the content of the entry. It is a whole number of at least -1, and -1 switches the check off. Too many
///         are reported as <c>too many spaces after hyphen</c> at the last space. Nothing is reported when the
///         hyphen is the last thing on its line. The content may itself start with a hyphen or a key (<c>- - a</c>,
///         <c>-   key: value</c>); the spaces are counted up to it. A hyphen in a flow collection is part of a
///         scalar and is not checked.
///     </para>
///     <para>
///         The rule checks the tokens of the document that the YAML scanner read before a failure, and only those
///         that are followed by two more tokens. The rule instance is immutable and safe for concurrent use; it is
///         synchronous and cannot be canceled.
///     </para>
///     <para>
///         The fix removes the surplus spaces. When a nested sequence or a mapping starts behind the hyphen, the
///         following lines of that block move to the left by the same number of spaces, so that the block keeps
///         its structure.
///     </para>
/// </remarks>
internal sealed class HyphensRule : IFixableRule
{
    /// <summary>
    ///     The most characters allowed after a hyphen, or <see cref="TokenSpacing.Off"/>.
    /// </summary>
    private readonly int _maxAfter;

    /// <summary>
    ///     Initializes a new instance of the <see cref="HyphensRule"/> class.
    /// </summary>
    /// <param name="maxAfter">The most characters allowed after a hyphen, or -1.</param>
    private HyphensRule(int maxAfter) => _maxAfter = maxAfter;

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts the option
    ///     <c>max-spaces-after</c>.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("hyphens", options =>
    {
        var reader = new OptionReader(options, "max-spaces-after");
        var maxAfter = reader.ReadInteger("max-spaces-after", 1, minimum: TokenSpacing.Off);
        return RuleCreation.FromReader(reader, () => new HyphensRule(maxAfter));
    }, RuleFixability.Full);

    /// <inheritdoc/>
    public string Id => "hyphens";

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
    ///     Finds the hyphens that have too many spaces after them and the edits that remove the surplus spaces.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <returns>The fixes in token order.</returns>
    private IEnumerable<RuleFix> AnalyzeTokens(SourceDocument document)
    {
        var stream = document.Tokens;
        for (var i = 0; i < stream.CheckedCount; i++)
        {
            var token = stream.Tokens[i];
            if (token.Kind != TokenKind.BlockEntry)
            {
                continue;
            }

            // A block that starts behind the hyphen (a nested sequence or a mapping) moves with the content
            var next = TokenSpacing.Next(stream, i);
            var after = next is null
                ? null
                : TokenSpacing.Evaluate(document, token, next, TokenSpacing.Off, _maxAfter, string.Empty, "too many spaces after hyphen");
            if (after is not null)
            {
                yield return FixEdits.WithReindent(after.Value, document, token, next!);
            }
        }
    }
}
