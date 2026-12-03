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
///     The <c>comments</c> rule: a comment must start with a space after its number signs, and a comment that
///     follows content must be separated from it by enough spaces.
/// </summary>
/// <remarks>
///     <para>
///         The option <c>require-starting-space</c> (default <see langword="true"/>) requires that the characters
///         after the number signs that start a comment are a space, or nothing; the finding is
///         <c>missing starting space in comment</c> at the first character after the number signs. The option
///         <c>ignore-shebangs</c> (default <see langword="true"/>) exempts a comment that starts with <c>#!</c> at
///         the first column of the first line. The option <c>min-spaces-from-content</c> (default 2) is the
///         fewest characters between content and a comment on the same line, a whole number of at least -1,
///         where -1 switches that check off; the finding is <c>too few spaces before comment: expected N</c> at
///         the number sign. A comment on a line of its own is not checked for the spaces before it. A number sign
///         inside a scalar, and a comment in the header of a block scalar, are not comments of the document.
///     </para>
///     <para>
///         The rule checks the comments that follow the tokens of the document that the YAML scanner read before
///         a failure, and only those that follow a token that is followed by two more tokens. The rule instance
///         is immutable and safe for concurrent use; it is synchronous and cannot be canceled.
///     </para>
///     <para>
///         The fix inserts the missing space after the number signs and the missing spaces in front of the
///         comment.
///     </para>
/// </remarks>
internal sealed class CommentsRule : IFixableRule
{
    /// <summary>
    ///     The character that starts a comment.
    /// </summary>
    private const char NumberSign = '#';

    /// <summary>
    ///     The text that starts a shebang comment.
    /// </summary>
    private const string Shebang = "#!";

    /// <summary>
    ///     Whether the characters after the number signs must start with a space.
    /// </summary>
    private readonly bool _requireStartingSpace;

    /// <summary>
    ///     Whether a shebang on the first line is exempt from the starting space.
    /// </summary>
    private readonly bool _ignoreShebangs;

    /// <summary>
    ///     The fewest characters allowed between content and a comment on the same line, or
    ///     <see cref="TokenSpacing.Off"/>.
    /// </summary>
    private readonly int _minSpacesFromContent;

    /// <summary>
    ///     Initializes a new instance of the <see cref="CommentsRule"/> class.
    /// </summary>
    /// <param name="requireStartingSpace">Whether the characters after the number signs must start with a space.</param>
    /// <param name="ignoreShebangs">Whether a shebang on the first line is exempt.</param>
    /// <param name="minSpacesFromContent">The fewest characters between content and a comment, or -1.</param>
    private CommentsRule(bool requireStartingSpace, bool ignoreShebangs, int minSpacesFromContent)
    {
        _requireStartingSpace = requireStartingSpace;
        _ignoreShebangs = ignoreShebangs;
        _minSpacesFromContent = minSpacesFromContent;
    }

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts the options
    ///     <c>require-starting-space</c>, <c>ignore-shebangs</c>, and <c>min-spaces-from-content</c>.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("comments", options =>
    {
        var reader = new OptionReader(options, "require-starting-space", "ignore-shebangs", "min-spaces-from-content");
        var requireStartingSpace = reader.ReadBoolean("require-starting-space", true);
        var ignoreShebangs = reader.ReadBoolean("ignore-shebangs", true);
        var minSpaces = reader.ReadInteger("min-spaces-from-content", 2, minimum: TokenSpacing.Off);
        return RuleCreation.FromReader(reader, () => new CommentsRule(requireStartingSpace, ignoreShebangs, minSpaces));
    }, RuleFixability.Full);

    /// <inheritdoc/>
    public string Id => "comments";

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
        return AnalyzeComments(document.Tokens).Select(fix => fix.Finding);
    }

    /// <inheritdoc/>
    public IEnumerable<RuleFix> Analyze(SourceDocument document, FixContext context)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(context);
        return AnalyzeComments(document.Tokens);
    }

    /// <summary>
    ///     Finds the comments that violate the rule and the edits that add the missing spaces.
    /// </summary>
    /// <param name="stream">The token view of the document.</param>
    /// <returns>The fixes in comment order; for one comment, the spaces before it come first.</returns>
    private IEnumerable<RuleFix> AnalyzeComments(TokenStream stream)
    {
        foreach (var comment in stream.Comments)
        {
            // Content before the comment must be at some distance from it; a comment on its own line has
            // nothing before it
            if (_minSpacesFromContent != TokenSpacing.Off && comment.IsInline)
            {
                var content = stream.Tokens[comment.TokenBefore];
                var spaces = comment.Start.Index - content.End.Index;
                if (spaces < _minSpacesFromContent)
                {
                    // The fix adds the missing spaces in front of the comment
                    var finding = new RuleFinding(
                        comment.Start.Line,
                        comment.Start.Column,
                        $"too few spaces before comment: expected {_minSpacesFromContent}");
                    yield return RuleFix.Of(
                        finding,
                        TextEdit.Insert(comment.Start.Index, new string(' ', _minSpacesFromContent - Math.Max(0, spaces))));
                }
            }

            if (_requireStartingSpace && !IsExemptShebang(comment))
            {
                // The number signs that start the comment are one run; what follows must be a space or nothing
                var signs = 0;
                while (signs < comment.Text.Length && comment.Text[signs] == NumberSign)
                {
                    signs++;
                }

                if (signs < comment.Text.Length && comment.Text[signs] != ' ')
                {
                    // The fix puts the space after the number signs
                    var finding = new RuleFinding(comment.Start.Line, comment.Start.Column + signs, "missing starting space in comment");
                    yield return RuleFix.Of(finding, TextEdit.Insert(comment.Start.Index + signs, " "));
                }
            }
        }
    }

    /// <summary>
    ///     Tells whether a comment is a shebang that the rule is set to ignore.
    /// </summary>
    /// <param name="comment">The comment.</param>
    /// <returns><see langword="true"/> for a comment at the first column of the first line that starts with <c>#!</c>.</returns>
    private bool IsExemptShebang(SourceComment comment) =>
        _ignoreShebangs
        && comment.Start.Line == 1
        && comment.Start.Column == 1
        && comment.Text.StartsWith(Shebang, StringComparison.Ordinal);
}
