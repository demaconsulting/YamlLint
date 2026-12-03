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
///     The <c>document-end</c> rule: a document must end with the marker <c>...</c>, or, with the option turned
///     off, must not.
/// </summary>
/// <remarks>
///     <para>
///         The option <c>present</c> (default <see langword="true"/>) chooses the direction. With <c>present</c>
///         on, a document that is followed by the marker <c>---</c> of the next document, or by the end of the
///         stream, without a marker <c>...</c> is reported as <c>missing document end "..."</c>: at column 1 of
///         the line of the next marker, or, at the end of the stream, on the last line of the text (the line before
///         the empty line after the final line break, or the line before the last when the text does not end with a
///         line break, and never before line 1; yamllint reports line 0 for a single line without a line break).
///         A directive, the start of the stream, and the empty text and comment-only text comply. With
///         <c>present</c> off, every marker <c>...</c> is reported as <c>found forbidden document end "..."</c> at
///         the position of the marker.
///     </para>
///     <para>
///         The rule checks the tokens of the document that the YAML scanner read before a failure, and only those
///         that are followed by two more tokens. The rule instance is immutable and safe for concurrent use; it is
///         synchronous and cannot be canceled.
///     </para>
///     <para>
///         The fix adds the marker on a line of its own, in front of the next start marker or at the end of the
///         text, or removes the forbidden marker. A marker that is the only thing that separates two documents is
///         needed, so removing it would change the loaded data and the fixing engine refuses that pass.
///     </para>
/// </remarks>
internal sealed class DocumentEndRule : IFixableRule
{
    /// <summary>
    ///     Whether the marker must be present (otherwise it must be absent).
    /// </summary>
    private readonly bool _present;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DocumentEndRule"/> class.
    /// </summary>
    /// <param name="present">Whether the marker must be present.</param>
    private DocumentEndRule(bool present) => _present = present;

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts the option
    ///     <c>present</c>.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("document-end", options =>
    {
        var reader = new OptionReader(options, "present");
        var present = reader.ReadBoolean("present", true);
        return RuleCreation.FromReader(reader, () => new DocumentEndRule(present));
    }, RuleFixability.Partial);

    /// <inheritdoc/>
    public string Id => "document-end";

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
    /// <param name="context">The context that gives the terminator to write with an added marker.</param>
    /// <returns>The fixes in token order.</returns>
    private IEnumerable<RuleFix> AnalyzeTokens(SourceDocument document, FixContext context)
    {
        var stream = document.Tokens;
        for (var i = 0; i < stream.CheckedCount; i++)
        {
            var token = stream.Tokens[i];
            var previous = i > 0 ? stream.Tokens[i - 1].Kind : TokenKind.StreamEnd;
            if (!_present)
            {
                if (token.Kind == TokenKind.DocumentEnd)
                {
                    var finding = new RuleFinding(token.Start.Line, token.Start.Column, "found forbidden document end \"...\"");
                    yield return RuleFix.Of(finding, FixEdits.RemoveMarker(document, token));
                }
            }
            else if (token.Kind == TokenKind.DocumentStart
                     && previous is not (TokenKind.StreamStart or TokenKind.DocumentEnd or TokenKind.Directive))
            {
                // A marker that follows content ends the document before it without an end marker; the end
                // marker goes on a line of its own in front of the line of the next start marker
                var finding = new RuleFinding(token.Start.Line, 1, "missing document end \"...\"");
                var lineStart = document.Lines[token.Start.Line - 1].StartIndex;
                yield return RuleFix.Of(finding, TextEdit.Insert(lineStart, "..." + context.NewLine));
            }
            else if (token.Kind == TokenKind.StreamEnd
                     && previous is not (TokenKind.StreamStart or TokenKind.DocumentEnd))
            {
                // The end of the stream is reported on the line of the last line feed, and not before line 1; the
                // end marker goes at the end of the text, after a line break when the text lacks one
                var lineFeeds = document.Lines.Count(line => line.Terminator.Length > 0);
                var finding = new RuleFinding(Math.Max(1, lineFeeds), 1, "missing document end \"...\"");
                var needsBreak = document.Lines.Count > 0 && document.Lines[^1].Terminator.Length == 0;
                yield return RuleFix.Of(
                    finding,
                    TextEdit.Insert(document.Text.Length, (needsBreak ? context.NewLine : string.Empty) + "..." + context.NewLine));
            }
        }
    }
}
