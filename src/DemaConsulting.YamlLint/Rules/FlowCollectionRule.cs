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
///     The shared algorithm of the rules for flow collections: <c>braces</c> for flow mappings and <c>brackets</c> for
///     flow sequences.
/// </summary>
/// <remarks>
///     <para>
///         Both rules have the same options and the same checks and differ only in the tokens that open and close the
///         collection and in the words of their messages, so they are thin subclasses of this class. The option
///         <c>forbid</c> (default <c>false</c>) is <c>true</c> to forbid every flow collection, or <c>non-empty</c>
///         to forbid every one that is not empty; each forbidden collection is reported as
///         <c>forbidden flow mapping</c> or <c>forbidden flow sequence</c> at the column after its opening token, and
///         its opening token is then not checked for spaces. The options <c>min-spaces-inside</c> (default 0) and
///         <c>max-spaces-inside</c> (default 0) limit the characters between the opening token and the first token
///         inside, and between the last token inside and the closing token, as <c>too few spaces inside</c> and
///         <c>too many spaces inside</c> with the word of the rule. A collection with nothing inside is empty; the
///         options <c>min-spaces-inside-empty</c> and <c>max-spaces-inside-empty</c> (default -1) limit the characters
///         between its two tokens as <c>too few spaces inside empty</c> and <c>too many spaces inside empty</c>, and the
///         value -1 means that the matching option for a collection that is not empty applies. Every spacing option is a
///         whole number of at least -1, and -1 switches that check off. Nothing is reported when the two tokens are on
///         different lines.
///     </para>
///     <para>
///         The rule checks the tokens of the document that the YAML scanner read before a failure, and only those
///         that are followed by two more tokens. Instances are immutable and safe for concurrent use; the rule is
///         synchronous and cannot be canceled.
///     </para>
///     <para>
///         The fix replaces the spaces inside the collection with the allowed number of spaces; a trailing comma
///         before too many spaces at the closing token is removed with them, so that the <c>commas</c> rule does not
///         undo the fix. A forbidden
///         collection has no fix, because it would have to be rewritten as a block collection.
///     </para>
/// </remarks>
internal abstract class FlowCollectionRule : IFixableRule
{
    /// <summary>
    ///     The names of the options that the rules for flow collections accept.
    /// </summary>
    private static readonly string[] OptionNames =
        ["forbid", "min-spaces-inside", "max-spaces-inside", "min-spaces-inside-empty", "max-spaces-inside-empty"];

    /// <summary>
    ///     The token that opens the collection.
    /// </summary>
    private readonly TokenKind _open;

    /// <summary>
    ///     The token that closes the collection.
    /// </summary>
    private readonly TokenKind _close;

    /// <summary>
    ///     The message for a forbidden collection.
    /// </summary>
    private readonly string _forbiddenMessage;

    /// <summary>
    ///     The word of the rule that the spacing messages use, such as <c>braces</c>.
    /// </summary>
    private readonly string _word;

    /// <summary>
    ///     Which collections are forbidden.
    /// </summary>
    private readonly ForbidMode _forbid;

    /// <summary>
    ///     The fewest characters inside a collection that is not empty, or <see cref="TokenSpacing.Off"/>.
    /// </summary>
    private readonly int _minInside;

    /// <summary>
    ///     The most characters inside a collection that is not empty, or <see cref="TokenSpacing.Off"/>.
    /// </summary>
    private readonly int _maxInside;

    /// <summary>
    ///     The fewest characters inside an empty collection, or <see cref="TokenSpacing.Off"/>.
    /// </summary>
    private readonly int _minInsideEmpty;

    /// <summary>
    ///     The most characters inside an empty collection, or <see cref="TokenSpacing.Off"/>.
    /// </summary>
    private readonly int _maxInsideEmpty;

    /// <summary>
    ///     Initializes a new instance of the <see cref="FlowCollectionRule"/> class.
    /// </summary>
    /// <param name="id">The identifier of the rule.</param>
    /// <param name="open">The kind of the token that opens the collection.</param>
    /// <param name="close">The kind of the token that closes the collection.</param>
    /// <param name="noun">The name of the collection in the forbidden message, such as <c>flow mapping</c>.</param>
    /// <param name="word">The word of the rule in the spacing messages, such as <c>braces</c>.</param>
    /// <param name="options">The validated options.</param>
    protected FlowCollectionRule(
        string id,
        TokenKind open,
        TokenKind close,
        string noun,
        string word,
        FlowCollectionOptions options)
    {
        Id = id;
        _open = open;
        _close = close;
        _forbiddenMessage = "forbidden " + noun;
        _word = word;
        _forbid = options.Forbid;
        _minInside = options.MinInside;
        _maxInside = options.MaxInside;

        // The value -1 of an option for an empty collection means that the option for other collections applies
        _minInsideEmpty = options.MinInsideEmpty == TokenSpacing.Off ? options.MinInside : options.MinInsideEmpty;
        _maxInsideEmpty = options.MaxInsideEmpty == TokenSpacing.Off ? options.MaxInside : options.MaxInsideEmpty;
    }

    /// <inheritdoc/>
    public string Id { get; }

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
    ///     Reads and validates the options that the rules for flow collections share, and creates the rule from them.
    /// </summary>
    /// <param name="options">The explicitly set options. Must not be <see langword="null"/>.</param>
    /// <param name="create">Creates the rule from the validated options.</param>
    /// <returns>The created rule, or every option problem.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> or <paramref name="create"/> is <see langword="null"/>.</exception>
    protected static RuleCreation CreateRule(
        IReadOnlyDictionary<string, OptionValue> options,
        Func<FlowCollectionOptions, FlowCollectionRule> create)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(create);

        var reader = new OptionReader(options, OptionNames);
        var forbid = reader.ReadFlowForbid("forbid");
        var minInside = reader.ReadInteger("min-spaces-inside", 0, minimum: TokenSpacing.Off);
        var maxInside = reader.ReadInteger("max-spaces-inside", 0, minimum: TokenSpacing.Off);
        var minInsideEmpty = reader.ReadInteger("min-spaces-inside-empty", TokenSpacing.Off, minimum: TokenSpacing.Off);
        var maxInsideEmpty = reader.ReadInteger("max-spaces-inside-empty", TokenSpacing.Off, minimum: TokenSpacing.Off);
        return RuleCreation.FromReader(
            reader,
            () => create(new FlowCollectionOptions(forbid, minInside, maxInside, minInsideEmpty, maxInsideEmpty)));
    }

    /// <summary>
    ///     Finds the forbidden collections and the spaces inside the collections that violate the limits, and the
    ///     edits that fix the spaces.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <returns>The fixes in token order; a forbidden collection has no fix.</returns>
    private IEnumerable<RuleFix> AnalyzeTokens(SourceDocument document)
    {
        var stream = document.Tokens;
        for (var i = 0; i < stream.CheckedCount; i++)
        {
            var token = stream.Tokens[i];
            if (token.Kind == _open)
            {
                var fix = AnalyzeOpening(document, i);
                if (fix is not null)
                {
                    yield return fix.Value;
                }
            }
            else if (token.Kind == _close)
            {
                // A closing token right after its opening token is the end of an empty collection, which the
                // opening token has checked
                var previous = TokenSpacing.Previous(stream, i);
                var fix = previous is null || previous.Kind == _open
                    ? null
                    : TokenSpacing.Evaluate(document, previous, token, _minInside, _maxInside, $"too few spaces inside {_word}", $"too many spaces inside {_word}");
                if (fix is not null)
                {
                    yield return DropTrailingComma(previous!, token, fix.Value);
                }
            }
        }
    }

    /// <summary>
    ///     Makes the fix of too many spaces before a closing token also remove a trailing comma in front of the gap.
    /// </summary>
    /// <param name="previous">The token before the closing token.</param>
    /// <param name="closing">The closing token.</param>
    /// <param name="fix">The fix of the gap.</param>
    /// <returns>
    ///     The fix that replaces the comma and the gap by the allowed spaces when <paramref name="previous"/> is a
    ///     comma and the gap is too wide, because the <c>commas</c> rule asks for a space after the comma and would
    ///     undo the removal of the gap; otherwise <paramref name="fix"/>.
    /// </returns>
    private static RuleFix DropTrailingComma(SourceToken previous, SourceToken closing, RuleFix fix)
    {
        if (previous.Kind != TokenKind.FlowEntry || !fix.IsFixable || !fix.Finding.Message.StartsWith("too many", StringComparison.Ordinal))
        {
            return fix;
        }

        var allowed = fix.Edits[0].Replacement;
        return RuleFix.Of(fix.Finding, TextEdit.Replace(previous.Start.Index, closing.Start.Index, allowed));
    }

    /// <summary>
    ///     Checks an opening token: a forbidden collection, or the spaces between it and the next token.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <param name="index">The index of the opening token.</param>
    /// <returns>The fix, or <see langword="null"/>.</returns>
    private RuleFix? AnalyzeOpening(SourceDocument document, int index)
    {
        var stream = document.Tokens;
        var token = stream.Tokens[index];
        var next = TokenSpacing.Next(stream, index);
        var empty = next is not null && next.Kind == _close;

        // A forbidden collection is reported at the column after its opening token and is not checked for spaces;
        // rewriting it as a block collection is not part of the fix
        if (_forbid == ForbidMode.All || (_forbid == ForbidMode.NonEmpty && !empty))
        {
            return RuleFix.Unfixable(new RuleFinding(token.Start.Line, token.Start.Column + 1, _forbiddenMessage));
        }

        if (next is null)
        {
            return null;
        }

        return empty
            ? TokenSpacing.Evaluate(document, token, next, _minInsideEmpty, _maxInsideEmpty, $"too few spaces inside empty {_word}", $"too many spaces inside empty {_word}")
            : TokenSpacing.Evaluate(document, token, next, _minInside, _maxInside, $"too few spaces inside {_word}", $"too many spaces inside {_word}");
    }
}
