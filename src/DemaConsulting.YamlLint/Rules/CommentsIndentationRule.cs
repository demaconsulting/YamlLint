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
///     The <c>comments-indentation</c> rule: a comment on a line of its own must be indented like the content
///     before it or after it.
/// </summary>
/// <remarks>
///     <para>
///         The rule has no options. For a comment on a line of its own, the indentation of the content after the
///         comment is the column of the next token (0 at the end of the text), and the indentation of the content
///         before it is the indentation of the line on which the previous token starts (0 at the start of the
///         text), raised to the indentation after the comment when that is larger. A comment that follows
///         another comment on its own line, with no token between them, must be indented like that comment. A
///         comment is accepted when it is indented like either; otherwise the finding is
///         <c>comment not indented like content</c> at the number sign. A comment that follows content on its line
///         is not checked, and neither is the first comment after a block scalar, because the lines of the scalar
///         can be indented as the author wants; the comments after that one must be indented like it.
///     </para>
///     <para>
///         The rule checks the comments that follow the tokens of the document that the YAML scanner read before
///         a failure, and only those that follow a token that is followed by two more tokens. The rule instance
///         is immutable and safe for concurrent use; it is synchronous and cannot be canceled.
///     </para>
///     <para>
///         The fix indents the comment like the content after it, or like the content before it when that is
///         nearer to the current indentation.
///     </para>
/// </remarks>
internal sealed class CommentsIndentationRule : IFixableRule
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="CommentsIndentationRule"/> class.
    /// </summary>
    private CommentsIndentationRule()
    {
    }

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts no options.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("comments-indentation", options =>
    {
        var reader = new OptionReader(options);
        return RuleCreation.FromReader(reader, () => new CommentsIndentationRule());
    }, RuleFixability.Full);

    /// <inheritdoc/>
    public string Id => "comments-indentation";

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
        return AnalyzeComments(document, FixContext.Default.NewLine).Select(fix => fix.Finding);
    }

    /// <inheritdoc/>
    public IEnumerable<RuleFix> Analyze(SourceDocument document, FixContext context)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(context);
        return AnalyzeComments(document, context.NewLine);
    }

    /// <summary>
    ///     Finds the comments on lines of their own that are not indented like the content around them and the
    ///     edits that indent them.
    /// </summary>
    /// <remarks>
    ///     A comment that follows another comment has to be indented like that one, so moving a comment moves
    ///     the comments that follow it in the same gap along with it: their edits belong to the fix of the
    ///     comment that caused the move, and a comment that is only moved along has no finding of its own. This
    ///     way the fixed text is clean after one pass, however long the run of comments is.
    /// </remarks>
    /// <param name="document">The document.</param>
    /// <param name="newLine">The line terminator that a fix adds at the end of a text that has none.</param>
    /// <returns>The fixes in comment order.</returns>
    private static List<RuleFix> AnalyzeComments(SourceDocument document, string newLine)
    {
        var stream = document.Tokens;
        var comments = stream.Comments;

        // The indentation that each comment has after the fixes
        var finalIndent = new int[comments.Count];
        var owners = new List<(RuleFinding Finding, List<TextEdit> Edits)>();
        for (var i = 0; i < comments.Count; i++)
        {
            var comment = comments[i];
            var indent = comment.Start.Column - 1;
            finalIndent[i] = indent;

            // A comment on the line of content is not checked, and neither is the first comment after a block
            // scalar, because the scalar can be indented as its author wants
            if (comment.IsInline || (comment.FollowsBlockScalar && comment.PreviousInGap < 0))
            {
                continue;
            }

            var before = stream.Tokens[comment.TokenBefore];
            var after = stream.Tokens[comment.TokenAfter];

            // The indentation after the comment, and the indentation before it, which is never less than that
            var next = after.Kind == TokenKind.StreamEnd ? 0 : after.Start.Column - 1;
            var previous = before.Kind == TokenKind.StreamStart ? 0 : IndentOf(document.Lines[before.Start.Line - 1]);
            if (previous <= next)
            {
                previous = next;
            }

            // A comment that follows another comment of its own line has to be indented like that one: as it is
            // for the finding, and as it will be after the fixes for the edit
            var currentPrevious = previous;
            var currentNext = next;

            // A text that ends in the middle of a line has its end as the content after the last comments, which moves
            // with the comments; the fix adds the line break first, so that the comment is compared with the start of a line
            var atEndOfText = after.Kind != TokenKind.StreamEnd && after.Start.Index >= document.Text.Length && after.Start.Column > 1;
            if (atEndOfText)
            {
                currentNext = 0;
                currentPrevious = before.Kind == TokenKind.StreamStart ? 0 : IndentOf(document.Lines[before.Start.Line - 1]);
            }

            if (comment.PreviousInGap >= 0 && !comments[comment.PreviousInGap].IsInline)
            {
                previous = comments[comment.PreviousInGap].Start.Column - 1;
                currentPrevious = finalIndent[comment.PreviousInGap];
            }

            var isFinding = indent != previous && indent != next;
            var needsMove = indent != currentPrevious && indent != currentNext;
            if (!isFinding && !needsMove)
            {
                continue;
            }

            // The fix moves the comment to the nearer of the two accepted indentations, to the content after
            // it when both are as near
            var line = document.Lines[comment.Start.Line - 1];
            TextEdit edit;
            if (needsMove)
            {
                var target = Math.Abs(indent - currentPrevious) < Math.Abs(indent - currentNext) ? currentPrevious : currentNext;
                finalIndent[i] = target;
                edit = TextEdit.Replace(line.StartIndex, comment.Start.Index, new string(' ', target));
            }
            else
            {
                // The comment before it moves to where this one is, which settles the finding without a change
                edit = TextEdit.Replace(line.StartIndex, comment.Start.Index, document.Text[line.StartIndex..comment.Start.Index]);
            }

            if (isFinding)
            {
                List<TextEdit> edits = [edit];
                if (atEndOfText)
                {
                    edits.Add(TextEdit.Insert(document.Text.Length, newLine));
                }

                owners.Add((new RuleFinding(comment.Start.Line, comment.Start.Column, "comment not indented like content"), edits));
            }
            else
            {
                owners[^1].Edits.Add(edit);
            }
        }

        return [.. owners.Select(owner => new RuleFix(owner.Finding, owner.Edits))];
    }
    /// <summary>
    ///     Counts the spaces that start a line.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <returns>The number of leading spaces.</returns>
    private static int IndentOf(SourceLine line)
    {
        var count = 0;
        while (count < line.Text.Length && line.Text[count] == ' ')
        {
            count++;
        }

        return count;
    }
}
