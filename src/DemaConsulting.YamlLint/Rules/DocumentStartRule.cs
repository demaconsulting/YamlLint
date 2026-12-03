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
///     The <c>document-start</c> rule: a document must start with the marker <c>---</c>, or, with the option
///     turned off, must not.
/// </summary>
/// <remarks>
///     <para>
///         The option <c>present</c> (default <see langword="true"/>) chooses the direction. With <c>present</c>
///         on, the first token of every document that is not a directive, a document start marker, or the end of
///         the stream, and that follows the start of the stream or a document end marker, is reported as
///         <c>missing document start "---"</c> at column 1 of the line of that token (a document end marker that
///         follows another one is itself such a token). With <c>present</c> off, every marker <c>---</c> is
///         reported as <c>found forbidden document start "---"</c> at the position of the marker. Text without
///         content, such as the empty text or only comments, and a document that starts with a directive or with
///         the marker, complies.
///     </para>
///     <para>
///         The rule checks the tokens of the document that the YAML scanner read before a failure, and only those
///         that are followed by two more tokens. The rule instance is immutable and safe for concurrent use; it is
///         synchronous and cannot be canceled.
///     </para>
///     <para>
///         The fix adds the marker on a line of its own in front of the first line of the document, or removes
///         the forbidden marker. A marker that separates two documents is needed, so removing it would change
///         the loaded data and the fixing engine refuses that pass.
///     </para>
/// </remarks>
internal sealed class DocumentStartRule : IFixableRule
{
    /// <summary>
    ///     Whether the marker must be present (otherwise it must be absent).
    /// </summary>
    private readonly bool _present;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DocumentStartRule"/> class.
    /// </summary>
    /// <param name="present">Whether the marker must be present.</param>
    private DocumentStartRule(bool present) => _present = present;

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts the option
    ///     <c>present</c>.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("document-start", options =>
    {
        var reader = new OptionReader(options, "present");
        var present = reader.ReadBoolean("present", true);
        return RuleCreation.FromReader(reader, () => new DocumentStartRule(present));
    }, RuleFixability.Partial);

    /// <inheritdoc/>
    public string Id => "document-start";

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
        return AnalyzeTokens(document, FixContext.Default).Select(fix => fix.Finding);
    }

    /// <inheritdoc/>
    public IEnumerable<RuleFix> Analyze(SourceDocument document, FixContext context)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(context);
        return AnalyzeTokens(document, context);
    }

    /// <summary>
    ///     Finds the documents that violate the rule and the edits that add or remove the marker.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <param name="context">The context that gives the terminator to write after an added marker.</param>
    /// <returns>The fixes in token order.</returns>
    private IEnumerable<RuleFix> AnalyzeTokens(SourceDocument document, FixContext context)
    {
        var stream = document.Tokens;
        for (var i = 0; i < stream.CheckedCount; i++)
        {
            var token = stream.Tokens[i];
            if (_present)
            {
                // The first token of a document, other than a directive or the marker, shows the marker is missing
                var previous = i > 0 ? stream.Tokens[i - 1].Kind : TokenKind.StreamEnd;
                if (previous is TokenKind.StreamStart or TokenKind.DocumentEnd
                    && token.Kind is not (TokenKind.StreamEnd or TokenKind.DocumentStart or TokenKind.Directive))
                {
                    // The marker goes on a line of its own in front of the line of the first token
                    var finding = new RuleFinding(token.Start.Line, 1, "missing document start \"---\"");
                    var lineStart = document.Lines[token.Start.Line - 1].StartIndex;
                    yield return RuleFix.Of(finding, TextEdit.Insert(lineStart, "---" + context.NewLine));
                }
            }
            else if (token.Kind == TokenKind.DocumentStart)
            {
                var finding = new RuleFinding(token.Start.Line, token.Start.Column, "found forbidden document start \"---\"");
                yield return RuleFix.Of(finding, FixEdits.RemoveMarker(document, token));
            }
        }
    }
}
