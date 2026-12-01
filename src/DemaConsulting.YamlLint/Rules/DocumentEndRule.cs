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
/// </remarks>
internal sealed class DocumentEndRule : ILintRule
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
    });

    /// <inheritdoc/>
    public string Id => "document-end";

    /// <inheritdoc/>
    public IEnumerable<RuleFinding> Check(SourceDocument document)
    {
        // Validate eagerly: an iterator method would only throw when the sequence is first enumerated
        ArgumentNullException.ThrowIfNull(document);
        return CheckTokens(document);
    }

    /// <summary>
    ///     Finds the documents that violate the rule.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <returns>The findings in token order.</returns>
    private IEnumerable<RuleFinding> CheckTokens(SourceDocument document)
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
                    yield return new RuleFinding(token.Start.Line, token.Start.Column, "found forbidden document end \"...\"");
                }
            }
            else if (token.Kind == TokenKind.DocumentStart
                     && previous is not (TokenKind.StreamStart or TokenKind.DocumentEnd or TokenKind.Directive))
            {
                // A marker that follows content ends the document before it without an end marker
                yield return new RuleFinding(token.Start.Line, 1, "missing document end \"...\"");
            }
            else if (token.Kind == TokenKind.StreamEnd
                     && previous is not (TokenKind.StreamStart or TokenKind.DocumentEnd))
            {
                // The end of the stream is reported on the line of the last line feed, and not before line 1
                var lineFeeds = document.Lines.Count(line => line.Terminator.Length > 0);
                yield return new RuleFinding(Math.Max(1, lineFeeds), 1, "missing document end \"...\"");
            }
        }
    }
}
