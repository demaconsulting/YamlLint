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
///     The <c>anchors</c> rule: reports aliases of anchors that are not declared, anchors that are declared more
///     than once, and anchors that no alias uses.
/// </summary>
/// <remarks>
///     <para>
///         The option <c>forbid-undeclared-aliases</c> (default <see langword="true"/>) reports an alias whose anchor is
///         not declared before it in the same document; <c>forbid-duplicated-anchors</c> (default
///         <see langword="false"/>) reports an anchor whose name an earlier anchor of the same document already
///         has; <c>forbid-unused-anchors</c> (default <see langword="false"/>) reports an anchor that no alias uses.
///         The findings are <c>found undeclared alias "NAME"</c>, <c>found duplicated anchor "NAME"</c>, and
///         <c>found unused anchor "NAME"</c>, each at the ampersand or asterisk. When a name is declared again,
///         aliases refer to the latest declaration; only the latest declaration of a name is checked for being
///         unused, and only when the document ended in the text that the scanner read.
///     </para>
///     <para>
///         The rule checks the tokens of the document that the YAML scanner read before a failure, and only those
///         that are followed by two more tokens. The rule instance is immutable and safe for concurrent use; it is
///         synchronous and cannot be canceled. <see cref="AnchorMap"/> gives a fixer the declarations and aliases
///         with their token indexes.
///     </para>
/// </remarks>
internal sealed class AnchorsRule : ILintRule
{
    /// <summary>
    ///     Whether an alias of an undeclared anchor is reported.
    /// </summary>
    private readonly bool _forbidUndeclared;

    /// <summary>
    ///     Whether an anchor that repeats an earlier name is reported.
    /// </summary>
    private readonly bool _forbidDuplicated;

    /// <summary>
    ///     Whether an anchor that no alias uses is reported.
    /// </summary>
    private readonly bool _forbidUnused;

    /// <summary>
    ///     Initializes a new instance of the <see cref="AnchorsRule"/> class.
    /// </summary>
    /// <param name="forbidUndeclared">Whether an alias of an undeclared anchor is reported.</param>
    /// <param name="forbidDuplicated">Whether an anchor that repeats an earlier name is reported.</param>
    /// <param name="forbidUnused">Whether an anchor that no alias uses is reported.</param>
    private AnchorsRule(bool forbidUndeclared, bool forbidDuplicated, bool forbidUnused)
    {
        _forbidUndeclared = forbidUndeclared;
        _forbidDuplicated = forbidDuplicated;
        _forbidUnused = forbidUnused;
    }

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts the options
    ///     <c>forbid-undeclared-aliases</c>, <c>forbid-duplicated-anchors</c>, and <c>forbid-unused-anchors</c>.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("anchors", options =>
    {
        var reader = new OptionReader(options, "forbid-undeclared-aliases", "forbid-duplicated-anchors", "forbid-unused-anchors");
        var undeclared = reader.ReadBoolean("forbid-undeclared-aliases", true);
        var duplicated = reader.ReadBoolean("forbid-duplicated-anchors", false);
        var unused = reader.ReadBoolean("forbid-unused-anchors", false);
        return RuleCreation.FromReader(reader, () => new AnchorsRule(undeclared, duplicated, unused));
    });

    /// <inheritdoc/>
    public string Id => "anchors";

    /// <inheritdoc/>
    public IEnumerable<RuleFinding> Check(SourceDocument document)
    {
        // Validate eagerly: an iterator method would only throw when the sequence is first enumerated
        ArgumentNullException.ThrowIfNull(document);
        return CheckTokens(document.Tokens);
    }

    /// <summary>
    ///     Finds the aliases and anchors that the options forbid.
    /// </summary>
    /// <param name="stream">The token view of the document.</param>
    /// <returns>The findings in document order.</returns>
    private List<RuleFinding> CheckTokens(TokenStream stream)
    {
        var map = AnchorMap.Read(stream);
        var findings = new List<(int Token, RuleFinding Finding)>();
        if (_forbidUndeclared)
        {
            foreach (var alias in map.Aliases.Where(a => a.DeclarationIndex < 0))
            {
                findings.Add((alias.TokenIndex, At(stream, alias.TokenIndex, $"found undeclared alias \"{alias.Name}\"")));
            }
        }

        foreach (var anchor in map.Anchors)
        {
            if (_forbidDuplicated && anchor.RepeatsEarlier)
            {
                findings.Add((anchor.TokenIndex, At(stream, anchor.TokenIndex, $"found duplicated anchor \"{anchor.Name}\"")));
            }

            if (_forbidUnused && anchor.IsLastOfScope && anchor.UseCount == 0)
            {
                findings.Add((anchor.TokenIndex, At(stream, anchor.TokenIndex, $"found unused anchor \"{anchor.Name}\"")));
            }
        }

        // The order of the tokens is the order of the text; the sort is stable for two findings at one anchor
        return [.. findings.OrderBy(f => f.Token).Select(f => f.Finding)];
    }

    /// <summary>
    ///     Builds a finding at the start of a token.
    /// </summary>
    /// <param name="stream">The token view.</param>
    /// <param name="index">The index of the token.</param>
    /// <param name="message">The message of the finding.</param>
    /// <returns>The finding.</returns>
    private static RuleFinding At(TokenStream stream, int index, string message)
    {
        var start = stream.Tokens[index].Start;
        return new RuleFinding(start.Line, start.Column, message);
    }
}
