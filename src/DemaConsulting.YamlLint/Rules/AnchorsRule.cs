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
///     <para>
///         The fix of a duplicated anchor renames it, and the aliases that refer to it, to a name that nothing in
///         the text uses (the name, an underscore, and the smallest number from 2 up), so that every alias keeps
///         the node that it refers to. The fix of an unused anchor removes the ampersand and the name, with the
///         blanks that belong to them, and removes a line that holds nothing else. An alias of an anchor that is
///         not declared has no fix, because no spelling keeps the document valid; neither has an anchor whose name
///         has a character other than a letter, a digit, a hyphen, or an underscore (loaders disagree where such a
///         name ends), and an unused anchor on a key that has no text.
///     </para>
/// </remarks>
internal sealed class AnchorsRule : IFixableRule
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
    }, RuleFixability.Partial);

    /// <inheritdoc/>
    public string Id => "anchors";

    /// <inheritdoc/>
    public FixPhase Phase => FixPhase.Content;

    /// <inheritdoc/>
    public DataRelaxation Relaxation => DataRelaxation.None;

    /// <inheritdoc/>
    public FixSafety Safety => FixSafety.Safe;

    /// <inheritdoc/>
    public IEnumerable<RuleFinding> Check(SourceDocument document)
    {
        // Validate eagerly: an iterator method would only throw when the sequence is first enumerated
        ArgumentNullException.ThrowIfNull(document);
        return CheckTokens(document).Select(fix => fix.Finding);
    }

    /// <inheritdoc/>
    public IEnumerable<RuleFix> Analyze(SourceDocument document, FixContext context)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(context);
        return CheckTokens(document);
    }

    /// <summary>
    ///     Finds the aliases and anchors that the options forbid, with the edits that fix them.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <returns>The fixes in document order.</returns>
    private List<RuleFix> CheckTokens(SourceDocument document)
    {
        var stream = document.Tokens;
        var map = AnchorMap.Read(stream);
        var findings = new List<(int Token, RuleFix Fix)>();
        if (_forbidUndeclared)
        {
            foreach (var alias in map.Aliases.Where(a => a.DeclarationIndex < 0))
            {
                var finding = At(stream, alias.TokenIndex, $"found undeclared alias \"{alias.Name}\"");
                findings.Add((alias.TokenIndex, RuleFix.Unfixable(finding)));
            }
        }

        // The names that a rename must not take
        var used = new HashSet<string>(map.Anchors.Select(a => a.Name).Concat(map.Aliases.Select(a => a.Name)), StringComparer.Ordinal);
        for (var i = 0; i < map.Anchors.Count; i++)
        {
            var anchor = map.Anchors[i];
            if (_forbidDuplicated && anchor.RepeatsEarlier)
            {
                var finding = At(stream, anchor.TokenIndex, $"found duplicated anchor \"{anchor.Name}\"");
                findings.Add((anchor.TokenIndex, IsPortableName(anchor.Name)
                    ? RuleFix.Of(finding, RenameEdits(stream, map, i, UniqueName(anchor.Name, used)))
                    : RuleFix.Unfixable(finding)));
            }

            if (_forbidUnused && anchor.IsLastOfScope && anchor.UseCount == 0)
            {
                var finding = At(stream, anchor.TokenIndex, $"found unused anchor \"{anchor.Name}\"");
                findings.Add((anchor.TokenIndex, IsPortableName(anchor.Name) && !IsEmptyKey(stream, anchor.TokenIndex)
                    ? RuleFix.Of(finding, RemoveEdit(document, stream.Tokens[anchor.TokenIndex]))
                    : RuleFix.Unfixable(finding)));
            }
        }

        // The order of the tokens is the order of the text; the sort is stable for two findings at one anchor
        return [.. findings.OrderBy(f => f.Token).Select(f => f.Fix)];
    }

    /// <summary>
    ///     Determines whether every loader reads an anchor name as a whole: letters, digits, hyphens, and underscores.
    /// </summary>
    /// <param name="name">The name of the anchor.</param>
    /// <returns><see langword="true"/> when the name has only those characters.</returns>
    private static bool IsPortableName(string name) =>
        name.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-');

    /// <summary>
    ///     Determines whether an anchor stands on a key that has no text, as in <c>&amp;a : value</c>.
    /// </summary>
    /// <param name="stream">The token view.</param>
    /// <param name="index">The index of the anchor token.</param>
    /// <returns><see langword="true"/> when the next token, after a tag, is the value indicator.</returns>
    private static bool IsEmptyKey(TokenStream stream, int index)
    {
        var next = index + 1;
        while (next < stream.CheckedCount && stream.Tokens[next].Kind is TokenKind.Tag or TokenKind.Anchor)
        {
            next++;
        }

        return next < stream.CheckedCount && stream.Tokens[next].Kind == TokenKind.Value;
    }

    /// <summary>
    ///     Chooses a name for an anchor that is declared again and remembers it as used.
    /// </summary>
    /// <param name="name">The name that was declared before.</param>
    /// <param name="used">The names that the text uses, to which the new name is added.</param>
    /// <returns>The name, an underscore, and the smallest number from 2 up that makes the name unused.</returns>
    private static string UniqueName(string name, HashSet<string> used)
    {
        var number = 2;
        string candidate;
        do
        {
            candidate = name + "_" + number.ToString(System.Globalization.CultureInfo.InvariantCulture);
            number++;
        }
        while (!used.Add(candidate));
        return candidate;
    }

    /// <summary>
    ///     Builds the edits that rename an anchor and the aliases that refer to it.
    /// </summary>
    /// <param name="stream">The token view.</param>
    /// <param name="map">The anchors and aliases.</param>
    /// <param name="declaration">The index of the anchor in <see cref="AnchorMap.Anchors"/>.</param>
    /// <param name="name">The new name.</param>
    /// <returns>The edit of the anchor followed by the edits of its aliases.</returns>
    private static TextEdit[] RenameEdits(TokenStream stream, AnchorMap map, int declaration, string name)
    {
        var anchor = stream.Tokens[map.Anchors[declaration].TokenIndex];
        var edits = new List<TextEdit> { TextEdit.Replace(anchor.Start.Index, anchor.End.Index, "&" + name) };
        foreach (var token in map.Aliases.Where(a => a.DeclarationIndex == declaration).Select(a => stream.Tokens[a.TokenIndex]))
        {
            edits.Add(TextEdit.Replace(token.Start.Index, token.End.Index, "*" + name));
        }

        return [.. edits];
    }

    /// <summary>
    ///     Builds the edit that removes an anchor.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="anchor">The anchor token.</param>
    /// <returns>The edit that removes the anchor with the blanks that belong to it, or the whole line when nothing else is on it.</returns>
    private static TextEdit RemoveEdit(SourceDocument document, SourceToken anchor)
    {
        var text = document.Text;
        var line = document.Lines[anchor.Start.Line - 1];
        var lineEnd = line.StartIndex + line.Text.Length;
        var start = anchor.Start.Index;
        var after = anchor.End.Index;
        while (after < lineEnd && text[after] is ' ' or '\t')
        {
            after++;
        }

        var before = start;
        while (before > line.StartIndex && text[before - 1] is ' ' or '\t')
        {
            before--;
        }

        // Nothing follows on the line: the blanks in front go too, and a line of nothing else disappears
        if (after >= lineEnd)
        {
            return before == line.StartIndex
                ? TextEdit.Delete(line.StartIndex, lineEnd + line.Terminator.Length)
                : TextEdit.Delete(before, after);
        }

        return TextEdit.Delete(start, after);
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
