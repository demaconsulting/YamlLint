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
///     The <c>quoted-strings</c> rule: requires, forbids, or limits the quotes around string values.
/// </summary>
/// <remarks>
///     <para>
///         The rule looks at the plain, single-quoted, and double-quoted scalars that follow a block or flow entry
///         indicator, a value indicator, a key, or a tag other than a <c>!!</c> tag; scalars that follow an anchor,
///         that stand alone in a document, or that are block scalars (<c>|</c> and <c>&gt;</c>) are not checked. A
///         plain scalar that is not a string (a number, a boolean, null, a timestamp) is not checked either. Keys
///         are checked only with <c>check-keys</c>, but a key that has a tag is treated as a value, as in yamllint.
///     </para>
///     <para>
///         The option <c>quote-type</c> (default <c>any</c>) is <c>single</c>, <c>double</c>, <c>consistent</c> (the quotes
///         of the first quoted string of the text), or <c>any</c>. The option <c>required</c> (default
///         <see langword="true"/>) is <see langword="true"/> (every string is quoted with the allowed quotes),
///         <see langword="false"/> (quotes are optional but must be of the allowed kind), or <c>only-when-needed</c>
///         (a string is quoted only when it needs quotes, see <see cref="ScalarQuoting"/>). The options
///         <c>extra-required</c> and <c>extra-allowed</c> (default: no patterns) are regular expressions: a plain
///         string that a pattern of <c>extra-required</c> matches anywhere must be quoted, and a quoted string that
///         a pattern of either option matches is never redundantly quoted. <c>extra-required</c> is not allowed
///         with <c>required: true</c>, and <c>extra-allowed</c> only with <c>required: only-when-needed</c>.
///         <c>allow-quoted-quotes</c> (default <see langword="false"/>) accepts a quoted string of another kind
///         than the allowed one when the string holds the other kind of quote. <c>check-keys</c> (default
///         <see langword="false"/>) applies the rule to keys.
///     </para>
///     <para>
///         The findings are <c>string value is not quoted with any quotes</c> (with the kind of <c>quote-type</c>),
///         <c>string value is not quoted</c> (for <c>extra-required</c>), and <c>string value is redundantly quoted
///         with any quotes</c>, with <c>key</c> in place of <c>value</c> for a key, at the first character of the
///         scalar. The rule checks the tokens of the document that the YAML scanner read before a failure, and only
///         those that are followed by two more tokens. The rule instance is immutable and safe for concurrent use;
///         it is synchronous and cannot be canceled. <see cref="FindIssues"/> gives a fixer the strings to correct.
///     </para>
///     <para>
///         The fix writes the value of the string, so that it loads unchanged, in the quotes that the options
///         allow: a missing quote or a quote of the wrong kind is replaced by single quotes (the allowed kind, or
///         single quotes when any kind is allowed), or by double quotes with escapes when a value has a character
///         that single quotes cannot hold; a redundant quote is removed. A string has no fix when the allowed kind
///         of quote cannot hold its value, when the plain spelling of a key would join the colon after it, when
///         it is a plain scalar that ends with a colon, or when a plain scalar starts with a question mark
///         in a flow collection.
///     </para>
///     <para>
///         A quoted string in a flow collection that has a question mark, starts or ends with a colon (for a key,
///         has a colon) is not reported as redundantly quoted, unlike yamllint: the quotes cannot be removed without
///         changing what a loader reads (PyYAML ends a plain scalar of a flow collection at a question mark and reads
///         a trailing colon as a key), so a report that no fix can settle would never go away. A colon in the
///         middle of a string (<c>a:b</c>, <c>http://example.com</c>) is reported and fixed as yamllint does.
///     </para>
/// </remarks>
internal sealed class QuotedStringsRule : IFixableRule
{
    /// <summary>
    ///     The kind of quotes that the options allow.
    /// </summary>
    private readonly string _quoteType;

    /// <summary>
    ///     When quotes are required.
    /// </summary>
    private readonly RequiredMode _required;

    /// <summary>
    ///     The patterns of the plain strings that must be quoted.
    /// </summary>
    private readonly PatternSet _extraRequired;

    /// <summary>
    ///     The patterns of the quoted strings that are never redundantly quoted.
    /// </summary>
    private readonly PatternSet _extraAllowed;

    /// <summary>
    ///     Whether a string of another kind of quotes is accepted when it holds the allowed kind of quote.
    /// </summary>
    private readonly bool _allowQuotedQuotes;

    /// <summary>
    ///     Whether keys are checked.
    /// </summary>
    private readonly bool _checkKeys;

    /// <summary>
    ///     Initializes a new instance of the <see cref="QuotedStringsRule"/> class.
    /// </summary>
    /// <param name="quoteType">The kind of quotes that the options allow.</param>
    /// <param name="required">When quotes are required.</param>
    /// <param name="extraRequired">The patterns of the plain strings that must be quoted.</param>
    /// <param name="extraAllowed">The patterns of the quoted strings that are never redundantly quoted.</param>
    /// <param name="allowQuotedQuotes">Whether a string of another kind of quotes is accepted when it holds the allowed kind of quote.</param>
    /// <param name="checkKeys">Whether keys are checked.</param>
    private QuotedStringsRule(
        string quoteType,
        RequiredMode required,
        PatternSet extraRequired,
        PatternSet extraAllowed,
        bool allowQuotedQuotes,
        bool checkKeys)
    {
        _quoteType = quoteType;
        _required = required;
        _extraRequired = extraRequired;
        _extraAllowed = extraAllowed;
        _allowQuotedQuotes = allowQuotedQuotes;
        _checkKeys = checkKeys;
    }

    /// <summary>
    ///     When quotes are required.
    /// </summary>
    private enum RequiredMode
    {
        /// <summary>
        ///     Every string must be quoted.
        /// </summary>
        Always,

        /// <summary>
        ///     Quotes are optional.
        /// </summary>
        Never,

        /// <summary>
        ///     A string is quoted only when it needs quotes.
        /// </summary>
        OnlyWhenNeeded
    }

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts the options
    ///     <c>quote-type</c>, <c>required</c>, <c>extra-required</c>, <c>extra-allowed</c>, <c>allow-quoted-quotes</c>,
    ///     and <c>check-keys</c>.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("quoted-strings", options =>
    {
        var reader = new OptionReader(
            options, "quote-type", "required", "extra-required", "extra-allowed", "allow-quoted-quotes", "check-keys");
        var quoteType = reader.ReadChoice("quote-type", "any", "any", "single", "double", "consistent");
        var (flag, onlyWhenNeeded) = reader.ReadFlagOrKeyword("required", true, "only-when-needed");
        var required = RequiredMode.Never;
        if (onlyWhenNeeded)
        {
            required = RequiredMode.OnlyWhenNeeded;
        }
        else if (flag)
        {
            required = RequiredMode.Always;
        }
        var extraRequired = reader.ReadPatterns("extra-required");
        var extraAllowed = reader.ReadPatterns("extra-allowed");
        var allowQuotedQuotes = reader.ReadBoolean("allow-quoted-quotes", false);
        var checkKeys = reader.ReadBoolean("check-keys", false);

        // yamllint refuses patterns that the chosen mode could never use
        if (required == RequiredMode.Always && extraRequired.Count > 0)
        {
            reader.AddProblem("extra-required", "option \"extra-required\" cannot be used with \"required: true\"");
        }

        if (required != RequiredMode.OnlyWhenNeeded && extraAllowed.Count > 0)
        {
            reader.AddProblem("extra-allowed", $"option \"extra-allowed\" cannot be used with \"required: {(required == RequiredMode.Always ? "true" : "false")}\"");
        }

        return RuleCreation.FromReader(
            reader,
            () => new QuotedStringsRule(quoteType, required, extraRequired, extraAllowed, allowQuotedQuotes, checkKeys));
    }, RuleFixability.Partial);

    /// <inheritdoc/>
    public string Id => "quoted-strings";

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
        return FindFixes(document).Select(fix => fix.Finding);
    }

    /// <inheritdoc/>
    public IEnumerable<RuleFix> Analyze(SourceDocument document, FixContext context)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(context);
        return FindFixes(document);
    }

    /// <summary>
    ///     Finds the strings whose quoting the options object to, each with the edit that corrects it.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <returns>The fixes in document order.</returns>
    private List<RuleFix> FindFixes(SourceDocument document)
    {
        var stream = document.Tokens;
        var fixes = new List<RuleFix>();
        foreach (var issue in FindIssues(stream))
        {
            var token = stream.Tokens[issue.TokenIndex];
            var finding = new RuleFinding(token.Start.Line, token.Start.Column, issue.Message);
            var replacement = Rewrite(document.Text, token, issue);
            fixes.Add(replacement is null
                ? RuleFix.Unfixable(finding)
                : RuleFix.Of(finding, TextEdit.Replace(token.Start.Index, token.End.Index, replacement)));
        }

        return fixes;
    }

    /// <summary>
    ///     Writes a string in the quoting that the options allow, without changing its value.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="token">The scalar token.</param>
    /// <param name="issue">What is wrong with the quoting.</param>
    /// <returns>The new text of the scalar, or <see langword="null"/> when no spelling is safe.</returns>
    private static string? Rewrite(string text, SourceToken token, QuotingDecision issue)
    {
        if (issue.Issue == QuotingIssue.RedundantlyQuoted)
        {
            // A plain key that is followed by a colon without a space would take the colon as a part of the key,
            // and a plain scalar that ends with a colon is read as a key in a flow collection
            var end = token.End.Index;
            var joinsColon = end + 1 < text.Length && text[end] == ':' && text[end + 1] is not (' ' or '\t' or '\r' or '\n');

            // Loaders disagree on some texts in a plain scalar of a flow collection; the rule does not report these
            var loadersDisagree = issue.InFlow && ScalarQuoting.IsAmbiguousInFlow(issue.Value, issue.IsKey);
            // A plain spelling that a YAML 1.2 loader reads as a number or a boolean (such as 1e3) would change the value
            // there, so the quotes stay: no fix may change the data under either schema
            var otherTypeInYaml12 = !ScalarResolver.CanonicalYaml12(issue.Value).StartsWith("str:", StringComparison.Ordinal);
            return joinsColon || loadersDisagree || otherTypeInYaml12 || issue.Value.EndsWith(':') ? null : issue.Value;
        }

        // The colon of a plain key of a flow mapping is read as a part of the key; there is no safe spelling
        if (token.ScalarStyle == TokenScalarStyle.Plain && text[token.End.Index - 1] == ':')
        {
            return null;
        }

        // Loaders disagree on a question mark that starts a plain scalar in a flow collection: some read the
        // key indicator of a single pair
        if (token.ScalarStyle == TokenScalarStyle.Plain && issue.InFlow && issue.Value.StartsWith('?'))
        {
            return null;
        }

        return issue.AllowedStyle switch
        {
            TokenScalarStyle.DoubleQuoted => QuotedScalarWriter.WriteDouble(issue.Value),
            TokenScalarStyle.SingleQuoted => QuotedScalarWriter.WriteSingle(issue.Value),
            _ => QuotedScalarWriter.WriteSingle(issue.Value) ?? QuotedScalarWriter.WriteDouble(issue.Value)
        };
    }

    /// <summary>
    ///     Finds the strings whose quoting the options object to, with the data that a fixer needs.
    /// </summary>
    /// <param name="stream">The token view of the document. Must not be <see langword="null"/>.</param>
    /// <returns>The strings to correct in document order.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream"/> is <see langword="null"/>.</exception>
    public IReadOnlyList<QuotingDecision> FindIssues(TokenStream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var found = new List<QuotingDecision>();

        // The kind of quotes of the first quoted string, for quote-type consistent
        TokenScalarStyle? consistent = null;
        var flowDepth = 0;
        for (var i = 0; i < stream.CheckedCount; i++)
        {
            var token = stream.Tokens[i];
            switch (token.Kind)
            {
                case TokenKind.FlowSequenceStart:
                case TokenKind.FlowMappingStart:
                    flowDepth++;
                    break;
                case TokenKind.FlowSequenceEnd:
                case TokenKind.FlowMappingEnd:
                    flowDepth = Math.Max(0, flowDepth - 1);
                    break;
                case TokenKind.Scalar when i > 0:
                    var decision = Decide(stream, i, flowDepth > 0, ref consistent);
                    if (decision is not null)
                    {
                        found.Add(decision);
                    }

                    break;
            }
        }

        return found.AsReadOnly();
    }

    /// <summary>
    ///     Determines whether a scalar has the kind of quotes that the option <c>quote-type</c> allows.
    /// </summary>
    /// <param name="style">The style of the scalar, quoted.</param>
    /// <param name="value">The decoded value of the scalar.</param>
    /// <param name="consistent">The style that the first quoted string had, or <see langword="null"/>; set by the first call.</param>
    /// <returns><see langword="true"/> when the quotes are allowed.</returns>
    private bool QuotesMatch(TokenScalarStyle style, string value, ref TokenScalarStyle? consistent)
    {
        var matches = _quoteType switch
        {
            "single" => style == TokenScalarStyle.SingleQuoted,
            "double" => style == TokenScalarStyle.DoubleQuoted,
            "consistent" => (consistent ??= style) == style,
            _ => true
        };

        // A string of another kind of quotes is allowed when it holds the other kind of quote, which it would
        // otherwise have to escape
        return matches || (_allowQuotedQuotes && HasQuotedQuotes(style, value));
    }

    /// <summary>
    ///     Determines whether a quoted string holds the other kind of quote.
    /// </summary>
    /// <param name="style">The style of the scalar.</param>
    /// <param name="value">The decoded value of the scalar.</param>
    /// <returns><see langword="true"/> for a single-quoted string with a double quote and for a double-quoted string with a single quote.</returns>
    private static bool HasQuotedQuotes(TokenScalarStyle style, string value) =>
        (style == TokenScalarStyle.SingleQuoted && value.Contains('"'))
        || (style == TokenScalarStyle.DoubleQuoted && value.Contains('\''));


    /// <summary>
    ///     Decides whether one scalar is quoted as the options require.
    /// </summary>
    /// <param name="stream">The token view.</param>
    /// <param name="index">The index of the scalar token; at least 1.</param>
    /// <param name="inFlow">Whether the scalar is inside a flow collection.</param>
    /// <param name="consistent">The style of the first quoted string, for quote-type consistent.</param>
    /// <returns>The decision, or <see langword="null"/> when the scalar is not checked or complies.</returns>
    private QuotingDecision? Decide(TokenStream stream, int index, bool inFlow, ref TokenScalarStyle? consistent)
    {
        var token = stream.Tokens[index];
        var previous = stream.Tokens[index - 1];
        var isKey = previous.Kind == TokenKind.Key;
        if (previous.Kind is not (TokenKind.BlockEntry or TokenKind.FlowEntry or TokenKind.FlowSequenceStart
                or TokenKind.Tag or TokenKind.Value or TokenKind.Key)
            || (isKey && !_checkKeys)

            // An explicit type, such as !!str or !!int, says what the value is
            || (previous.Kind == TokenKind.Tag && previous.Value.StartsWith("!!", StringComparison.Ordinal))

            // Block scalars are not checked
            || token.ScalarStyle is TokenScalarStyle.Literal or TokenScalarStyle.Folded)
        {
            return null;
        }

        var value = token.Value;
        var plain = token.ScalarStyle == TokenScalarStyle.Plain;
        var resolvesToString = ScalarQuoting.ResolvesToString(value);

        // A number, boolean, null, or timestamp is not a string
        if (plain && !resolvesToString)
        {
            return null;
        }

        var noun = isKey ? "key" : "value";
        string? message = null;
        var issue = QuotingIssue.WrongQuoteType;
        switch (_required)
        {
            case RequiredMode.Always:
                if (plain || !QuotesMatch(token.ScalarStyle, value, ref consistent))
                {
                    message = $"string {noun} is not quoted with {_quoteType} quotes";
                    issue = plain ? QuotingIssue.NotQuoted : QuotingIssue.WrongQuoteType;
                }

                break;
            case RequiredMode.Never:
                if (!plain && !QuotesMatch(token.ScalarStyle, value, ref consistent))
                {
                    message = $"string {noun} is not quoted with {_quoteType} quotes";
                }
                else if (plain && _extraRequired.IsMatch(value))
                {
                    message = $"string {noun} is not quoted";
                    issue = QuotingIssue.NotQuoted;
                }

                break;
            default:
                if (!plain && resolvesToString && value.Length > 0 && !ScalarQuoting.RequiresQuotes(value, inFlow)
                    && !(inFlow && ScalarQuoting.IsAmbiguousInFlow(value, isKey)))
                {
                    // A string that an option forces or allows to be quoted is not redundantly quoted
                    if (!_extraRequired.IsMatch(value) && !_extraAllowed.IsMatch(value))
                    {
                        message = $"string {noun} is redundantly quoted with {_quoteType} quotes";
                        issue = QuotingIssue.RedundantlyQuoted;
                    }
                }
                else if (!plain && !QuotesMatch(token.ScalarStyle, value, ref consistent))
                {
                    message = $"string {noun} is not quoted with {_quoteType} quotes";
                }
                else if (plain && _extraRequired.IsMatch(value))
                {
                    message = $"string {noun} is not quoted";
                    issue = QuotingIssue.NotQuoted;
                }

                break;
        }

        return message is null
            ? null
            : new QuotingDecision(index, isKey, value, token.ScalarStyle, inFlow, issue, AllowedStyleFor(consistent, issue), message);
    }

    /// <summary>
    ///     Gets the only quoted style that the option <c>quote-type</c> allows.
    /// </summary>
    /// <param name="consistent">The style of the first quoted string, or <see langword="null"/>.</param>
    /// <param name="issue">The issue that was found.</param>
    /// <returns>
    ///     The style for single and double quotes, the style of the first quoted string for <c>consistent</c> when
    ///     there was one, and <see langword="null"/> when any quoted style is allowed or the string is redundantly quoted.
    /// </returns>
    private TokenScalarStyle? AllowedStyleFor(TokenScalarStyle? consistent, QuotingIssue issue)
    {
        if (issue == QuotingIssue.RedundantlyQuoted)
        {
            return null;
        }

        return _quoteType switch
        {
            "single" => TokenScalarStyle.SingleQuoted,
            "double" => TokenScalarStyle.DoubleQuoted,
            "consistent" => consistent,
            _ => null
        };
    }
}
