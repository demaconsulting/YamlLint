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
///     The <c>colons</c> rule: limits the spaces before and after the colon of a mapping and after the question
///     mark of an explicit key.
/// </summary>
/// <remarks>
///     <para>
///         The option <c>max-spaces-before</c> (default 0) is the most characters allowed between a key and its
///         colon, and <c>max-spaces-after</c> (default 1) the most between the colon and the value. Both are whole
///         numbers of at least -1, and -1 switches that check off. Too many characters before a colon are reported
///         as <c>too many spaces before colon</c> and after it as <c>too many spaces after colon</c>, each at the
///         last space; the same limit as after a colon applies after the question mark of an explicit key, which is
///         reported as <c>too many spaces after question mark</c>. Nothing is reported when the neighbor is on
///         another line, such as a value on the next line or a comment-only rest of the line. Keys that are
///         anchors, tags, quoted scalars, flow collections, or empty are treated like any other key, and the
///         colons of flow mappings are checked like those of block mappings. The one exception is an alias key
///         (<c>*a : x</c>): as in yamllint, the colon of an alias that is followed by exactly one space is not
///         checked before or after, because an alias name may contain a colon and the space is required.
///     </para>
///     <para>
///         The rule checks the tokens of the document that the YAML scanner read before a failure, and only those
///         that are followed by two more tokens. The rule instance is immutable and safe for concurrent use; it is
///         synchronous and cannot be canceled.
///     </para>
///     <para>
///         The fix replaces the gap with the allowed number of spaces. A fix that would make a plain key and its
///         value one scalar (a limit of 0 after the colon of a block mapping) changes the loaded data and is
///         refused by the fixing engine.
///     </para>
/// </remarks>
internal sealed class ColonsRule : IFixableRule
{
    /// <summary>
    ///     The most characters allowed before a colon, or <see cref="TokenSpacing.Off"/>.
    /// </summary>
    private readonly int _maxBefore;

    /// <summary>
    ///     The most characters allowed after a colon or a question mark, or <see cref="TokenSpacing.Off"/>.
    /// </summary>
    private readonly int _maxAfter;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ColonsRule"/> class.
    /// </summary>
    /// <param name="maxBefore">The most characters allowed before a colon, or -1.</param>
    /// <param name="maxAfter">The most characters allowed after a colon or a question mark, or -1.</param>
    private ColonsRule(int maxBefore, int maxAfter)
    {
        _maxBefore = maxBefore;
        _maxAfter = maxAfter;
    }

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts the options
    ///     <c>max-spaces-before</c> and <c>max-spaces-after</c>.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("colons", options =>
    {
        var reader = new OptionReader(options, "max-spaces-before", "max-spaces-after");
        var maxBefore = reader.ReadInteger("max-spaces-before", 0, minimum: TokenSpacing.Off);
        var maxAfter = reader.ReadInteger("max-spaces-after", 1, minimum: TokenSpacing.Off);
        return RuleCreation.FromReader(reader, () => new ColonsRule(maxBefore, maxAfter));
    }, RuleFixability.Full);

    /// <inheritdoc/>
    public string Id => "colons";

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
    ///     Finds the colons and question marks that have too many spaces around them and the edits that remove
    ///     the surplus spaces.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <returns>The fixes in token order.</returns>
    private IEnumerable<RuleFix> AnalyzeTokens(SourceDocument document)
    {
        var stream = document.Tokens;
        for (var i = 0; i < stream.CheckedCount; i++)
        {
            var token = stream.Tokens[i];
            var previous = TokenSpacing.Previous(stream, i);
            var next = TokenSpacing.Next(stream, i);

            if (token.Kind == TokenKind.Value && !IsAliasKeyColon(previous, token))
            {
                // The colon of a mapping: the gap to the key before it and to the value after it. The name of an
                // alias key may contain a colon, so the colon of an alias key keeps one space in front of it
                var before = previous is null
                    ? null
                    : TokenSpacing.Evaluate(document, previous, token, TokenSpacing.Off, _maxBefore, string.Empty, "too many spaces before colon");
                if (before is not null)
                {
                    yield return previous is { Kind: TokenKind.Alias } ? KeepOneSpace(before.Value) : before.Value;
                }

                // A block that starts behind the colon of an explicit value moves with the content when the gap shrinks
                var after = next is null
                    ? null
                    : TokenSpacing.Evaluate(document, token, next, TokenSpacing.Off, _maxAfter, string.Empty, "too many spaces after colon");
                if (after is not null)
                {
                    yield return FixEdits.WithReindent(after.Value, document, token, next!);
                }
            }
            else if (token.IsExplicitKey && next is not null)
            {
                // The question mark of an explicit key follows the same limit as the colon; a block that starts
                // behind it moves with the content when the gap shrinks
                var after = TokenSpacing.Evaluate(document, token, next, TokenSpacing.Off, _maxAfter, string.Empty, "too many spaces after question mark");
                if (after is not null)
                {
                    yield return FixEdits.WithReindent(after.Value, document, token, next);
                }
            }
        }
    }

    /// <summary>
    ///     Makes a fix of the gap in front of the colon of an alias key leave one space, which is the one spacing
    ///     that ends the name of the alias.
    /// </summary>
    /// <param name="fix">The fix of the gap.</param>
    /// <returns>The fix with a replacement of at least one space; a fix without edits stays as it is.</returns>
    private static RuleFix KeepOneSpace(RuleFix fix)
    {
        if (!fix.IsFixable || fix.Edits[0].Replacement.Length > 0)
        {
            return fix;
        }

        var gap = fix.Edits[0];
        return new RuleFix(fix.Finding, [new TextEdit(gap.Start, gap.Length, " ")]);
    }

    /// <summary>
    ///     Determines whether a colon follows an alias key after exactly one space, the one spacing that yamllint
    ///     does not check on either side of the colon.
    /// </summary>
    /// <param name="previous">The token before the colon, or <see langword="null"/> for the first token.</param>
    /// <param name="colon">The colon token.</param>
    /// <returns>
    ///     <see langword="true"/> when <paramref name="previous"/> is an alias and one character separates it from
    ///     the colon; otherwise <see langword="false"/>.
    /// </returns>
    private static bool IsAliasKeyColon(SourceToken? previous, SourceToken colon)
    {
        // An alias name may contain a colon, so a space is the only way to end an alias key (*a : x) and the
        // single space is the required form. yamllint skips both gap checks for it.
        return previous is { Kind: TokenKind.Alias } && colon.Start.Index - previous.End.Index == 1;
    }
}
