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

using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="CommentsIndentationRule"/>.
/// </summary>
/// <remarks>
///     The expected findings are the output of yamllint 1.38 for the same texts, except where a test says that the
///     rule differs. Documents are built from lines where line endings and a missing final line feed matter.
///     Directive comments are applied by the linting engine, not by the rule; the engine tests cover them.
/// </remarks>
public class CommentsIndentationRuleTests
{
    /// <summary>
    ///     The message for a comment that is not indented like the content.
    /// </summary>
    private const string NotIndented = "comment not indented like content";

    /// <summary>
    ///     Creates the rule with no options.
    /// </summary>
    /// <returns>The rule.</returns>
    private static ILintRule CreateRule() =>
        CommentsIndentationRule.Descriptor.Create(new Dictionary<string, OptionValue>()).Rule!;

    /// <summary>
    ///     Checks a text with the rule.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string text) => [.. CreateRule().Check(SourceDocument.Create(text))];

    /// <summary>
    ///     Validates that a comment that is not indented like the content before or after it is reported at the
    ///     number sign.
    /// </summary>
    [Theory]
    [InlineData("a:\n  b: 1\n    # c\nd: 2\n", 3, 5)]
    [InlineData("a:\n# c\n  b: 1\n", 2, 1)]
    [InlineData("a:\n   # c\n  b: 1\n", 2, 4)]
    [InlineData(" # c\na: 1\n", 1, 2)]
    [InlineData("a: 1\n # c\n", 2, 2)]
    [InlineData("a:\n  b:\n    c: 1\n  # x\n# y\nd: 1\n", 4, 3)]
    [InlineData("- a\n # c\n- b\n", 2, 2)]
    [InlineData("- a\n- b\n  # c\n", 3, 3)]
    [InlineData("{a: 1,\n   # c\n b: 2}\n", 2, 4)]
    [InlineData("a: [\n  b,\n    # c\n  c]\n", 3, 5)]
    [InlineData("a: 'x'\n   # c\nb: 1\n", 2, 4)]
    [InlineData("a:\n  - b\n# c\n  - d\n", 3, 1)]
    [InlineData("a:\n  - b\n    # c\n  - d\n", 3, 5)]
    [InlineData("a:\n  - b\n      # c\nd: 1\n", 3, 7)]
    [InlineData("? a\n  # c\n: b\n", 2, 3)]
    [InlineData("a: x\n  # y\n", 2, 3)]
    [InlineData("  # c\n", 1, 3)]
    public void CommentsIndentationRule_Check_CommentNotIndentedLikeContent_ReportsAtTheNumberSign(string text, int line, int column)
    {
        // Arrange: the text under test

        // Act: check
        var findings = Check(text);

        // Assert: one finding at the number sign
        Assert.Equal([new RuleFinding(line, column, NotIndented)], findings);
    }

    /// <summary>
    ///     Validates that a comment indented like the content before it or after it is accepted.
    /// </summary>
    [Theory]
    [InlineData("a:\n  b: 1\n  # c\nd: 2\n")]
    [InlineData("a:\n  b: 1\n# c\nd: 2\n")]
    [InlineData("a:\n  # c\n  b: 1\n")]
    [InlineData("# c\na: 1\n")]
    [InlineData("a: 1\n# c\n")]
    [InlineData("- - a\n  # c\n  - b\n")]
    [InlineData("[a,\n # c\n b]\n")]
    [InlineData("a:\n  - b\n  # c\n  - d\n")]
    [InlineData("a:\n  - b\n  # c\nd: 1\n")]
    [InlineData("a: &x\n  # c\n  b: 1\n")]
    [InlineData("a:\n  b: 1\n# c\n")]
    [InlineData("a: 1\n  \n# c\n")]
    [InlineData("a:\n  b: 1\n\n  # c\n\n  d: 2\n")]
    [InlineData("%YAML 1.2\n# c\n---\na: 1\n")]
    [InlineData("a: 1\n---\n# c\n")]
    [InlineData("a: 1\n...\n# c\n---\nb: 2\n")]
    [InlineData("a: 1 # c\n")]
    [InlineData("")]
    [InlineData("#")]
    public void CommentsIndentationRule_Check_CommentIndentedLikeContent_ReportsNothing(string text)
    {
        // Arrange: the text under test

        // Act: check
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a comment after content on the same line is not checked.
    /// </summary>
    [Theory]
    [InlineData("a: 1 # c\n")]
    [InlineData("a:\n  b: 1 # c\nd: 2 # e\n")]
    [InlineData("a: [1, # c\n  2]\n")]
    [InlineData("- # c\n  a\n")]
    public void CommentsIndentationRule_Check_InlineComment_IsNotChecked(string text)
    {
        // Arrange: the text under test, whose inline comments are not on the indentation of any content
        var comments = SourceDocument.Create(text).Tokens.Comments;

        // Act: check
        var findings = Check(text);

        // Assert: every comment of the text is inline, and none is reported
        Assert.All(comments, c => Assert.True(c.IsInline));
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that an inline comment does not set the indentation that the next comment must follow.
    /// </summary>
    [Fact]
    public void CommentsIndentationRule_Check_InlineCommentBeforeOwnLineComment_IsNotTheReference()
    {
        // Arrange: an inline comment, then a comment on its own line that is indented more than the content
        var text = Yaml.Lines("a: 1 # i", "  # c", "b: 2");

        // Act: check
        var findings = Check(text);

        // Assert: the comment is compared with the content, not with the inline comment
        Assert.Equal([new RuleFinding(2, 3, NotIndented)], findings);
    }

    /// <summary>
    ///     Validates that a comment after another comment on its own line has to be indented like that comment.
    /// </summary>
    [Theory]
    [InlineData("a:\n  b: 1\n  # c1\n  # c2\n# c3\nd: 2\n", 0)]
    [InlineData("a:\n  b: 1\n  # c1\n    # c2\nd: 2\n", 1)]
    [InlineData("a:\n  b: 1\n    # c1\n  # c2\nd: 2\n", 2)]
    [InlineData("a: 1\n  # c1\n# c2\nb: 2\n", 1)]
    [InlineData("# a\n  # b\n", 1)]
    [InlineData("  # a\n  # b\n", 1)]
    [InlineData("a:\n  b: 1\n  # c\n# d", 2)]
    public void CommentsIndentationRule_Check_ConsecutiveComments_FollowTheFirst(string text, int expected)
    {
        // Arrange: the text under test

        // Act: check
        var findings = Check(text);

        // Assert: the number of comments that are not indented like the first one or the content
        Assert.Equal(expected, findings.Count);
    }

    /// <summary>
    ///     Validates the positions of the findings of consecutive comments.
    /// </summary>
    [Fact]
    public void CommentsIndentationRule_Check_ConsecutiveComments_ReportsEachInTextOrder()
    {
        // Arrange: a comment that is too deep, then one at the content
        var text = Yaml.Lines("a:", "  b: 1", "    # c1", "  # c2", "d: 2");

        // Act: check
        var findings = Check(text);

        // Assert: both are reported, because the second is not indented like the first
        Assert.Equal([new RuleFinding(3, 5, NotIndented), new RuleFinding(4, 3, NotIndented)], findings);
    }

    /// <summary>
    ///     Validates that the first comment after a block scalar is not checked, and that the comments after it
    ///     must be indented like it.
    /// </summary>
    [Theory]
    [InlineData("a: |\n    x\n  # c\nb: 1\n", 0)]
    [InlineData("a:\n  b: |\n    x\n # c\n  d: 1\n", 0)]
    [InlineData("a: |\n  x\n  # c\nb: 1\n", 0)]
    [InlineData("a: >\n  x\n    # c\n", 0)]
    [InlineData("a: |\n  x\n\n   # c\n", 0)]
    [InlineData("a: |\n  x\n# c\n", 0)]
    [InlineData("a: |\n  x\n# y\n# z\n", 0)]
    [InlineData("a: |\n  x\n# y\n  # z\n", 1)]
    [InlineData("a: |\n    x\n# c\n   # c2\n", 1)]
    [InlineData("a: |\n    x\n  # c\n   # d\nb: 1\n", 1)]
    public void CommentsIndentationRule_Check_CommentAfterBlockScalar_IsExemptOnlyForTheFirst(string text, int expected)
    {
        // Arrange: the text under test, in which every comment of the document follows a block scalar
        var comments = SourceDocument.Create(text).Tokens.Comments;

        // Act: check
        var findings = Check(text);

        // Assert: the number of comments that are reported
        Assert.All(comments, c => Assert.True(c.FollowsBlockScalar));
        Assert.Equal(expected, findings.Count);
    }

    /// <summary>
    ///     Validates the position of a comment after a block scalar that follows a comment.
    /// </summary>
    [Fact]
    public void CommentsIndentationRule_Check_SecondCommentAfterBlockScalar_ReportsAtTheNumberSign()
    {
        // Arrange: two comments after a block scalar, the second indented differently
        var text = Yaml.Lines("a: |", "  x", "# y", "  # z");

        // Act: check
        var findings = Check(text);

        // Assert: the second comment is reported
        Assert.Equal([new RuleFinding(4, 3, NotIndented)], findings);
    }

    /// <summary>
    ///     Validates that a comment inside a block scalar or a quoted scalar is not a comment.
    /// </summary>
    [Theory]
    [InlineData("a: |\n  x\n  # c\n   # d\nb: 1\n")]
    [InlineData("a: |\n  # x\n     # y\n")]
    [InlineData("a: | # c\n  x\n")]
    [InlineData("a: 'x\n     # c'\n")]
    [InlineData("a: \"x\n  y # z\"\n")]
    public void CommentsIndentationRule_Check_NumberSignInScalar_IsNotAComment(string text)
    {
        // Arrange: the text under test, which the scanner reads without a comment
        var comments = SourceDocument.Create(text).Tokens.Comments;

        // Act: check
        var findings = Check(text);

        // Assert: there is no comment, and nothing is reported
        Assert.Empty(comments);
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that comments before and after a document marker are compared with the content of their
    ///     document.
    /// </summary>
    [Theory]
    [InlineData("---\n# c\n---\n  # d\na: 1\n", 4, 3)]
    [InlineData("a: 1\n---\n  # c\nb: 2\n", 3, 3)]
    [InlineData("%YAML 1.2\n  # c\n---\na: 1\n", 2, 3)]
    public void CommentsIndentationRule_Check_SeveralDocuments_ComparesWithContentOfEachDocument(string text, int line, int column)
    {
        // Arrange: the text under test, which has comments next to document markers or directives
        var comments = SourceDocument.Create(text).Tokens.Comments;

        // Act: check
        var findings = Check(text);

        // Assert: the comment that is indented differently is reported, and it is one of the comments of the text
        Assert.Contains(comments, c => c.Start.Line == line && c.Start.Column == column);
        Assert.Equal([new RuleFinding(line, column, NotIndented)], findings);
    }

    /// <summary>
    ///     Validates the comments at the end of a text without a final line break, which are compared with the
    ///     column at which the text ends, as in yamllint.
    /// </summary>
    [Theory]
    [InlineData("a:\n  b: 1\n  # c", 3, 3)]
    [InlineData("a:\n  b: 1\n    # c", 3, 5)]
    [InlineData("a: 1\n#c", 2, 1)]
    public void CommentsIndentationRule_Check_LastCommentWithoutFinalLineBreak_IsComparedWithTheEndOfText(string text, int line, int column)
    {
        // Arrange: the text under test, which ends with a comment and no line break
        var last = SourceDocument.Create(text).Tokens.Comments[^1];

        // Act: check
        var findings = Check(text);

        // Assert: the comment ends the text, and it is reported
        Assert.Equal(text.Length, last.End.Index);
        Assert.Equal([new RuleFinding(line, column, NotIndented)], findings);
    }

    /// <summary>
    ///     Validates that carriage return line feed endings give the same findings as line feed endings.
    /// </summary>
    [Fact]
    public void CommentsIndentationRule_Check_CrlfAndLf_GiveSameFindings()
    {
        // Arrange: the same lines with both line endings
        string[] lines = ["a: 1", "# c", "  # d", "b: 2"];

        // Act: check both
        var lf = Check(Yaml.Lines(lines));
        var crlf = Check(Yaml.LinesCrlf(lines));

        // Assert: the same finding
        Assert.Equal(lf, crlf);
        Assert.Equal([new RuleFinding(3, 3, NotIndented)], lf);
    }

    /// <summary>
    ///     Validates that the columns count code points, so that characters outside the Basic Multilingual Plane
    ///     before a comment do not shift the indentation that it is compared with.
    /// </summary>
    [Fact]
    public void CommentsIndentationRule_Check_AstralCharacters_DoNotShiftTheComparison()
    {
        // Arrange: astral characters in the content before the comment and in the key after it
        var text = Yaml.Lines("a: \U0001F600", "  # c", "\U0001F600: 1");

        // Act: check
        var findings = Check(text);

        // Assert: the comment is compared with the columns of the code points
        Assert.Equal([new RuleFinding(2, 3, NotIndented)], findings);
    }

    /// <summary>
    ///     Validates that a syntax error does not stop the rule from checking the comments before the error.
    /// </summary>
    [Fact]
    public void CommentsIndentationRule_Check_TextWithSyntaxError_ChecksCommentsBeforeTheError()
    {
        // Arrange: entries, a comment that is too deep, entries, and a quoted scalar that is never closed
        var text = Yaml.Lines("a: 1", "  # c", "b: 2", "c: 3", "d: 'x");
        Assert.NotNull(SourceDocument.Create(text).Tokens.Failure);

        // Act: check
        var findings = Check(text);

        // Assert: the finding before the error is reported
        Assert.Equal([new RuleFinding(2, 3, NotIndented)], findings);
    }

    /// <summary>
    ///     Validates that a failure before any token was settled leaves nothing to check and does not throw.
    /// </summary>
    [Theory]
    [InlineData("  # c\n'x\n")]
    [InlineData("'x\n  # c\n")]
    public void CommentsIndentationRule_Check_FailureBeforeContent_ReportsNothing(string text)
    {
        // Arrange: a text on which the scanner fails before it has settled the first tokens
        Assert.NotNull(SourceDocument.Create(text).Tokens.Failure);

        // Act: check
        var findings = Check(text);

        // Assert: nothing is reported and nothing is thrown
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the rule has its identifier and is created without options, and that any option is
    ///     reported as unknown together with the others.
    /// </summary>
    [Fact]
    public void CommentsIndentationRule_Create_Options_AcceptsNoneAndRejectsAny()
    {
        // Arrange: no options, and two options that the rule does not have
        var none = new Dictionary<string, OptionValue>();
        var unknown = new Dictionary<string, OptionValue>
        {
            ["min-spaces-from-content"] = OptionValue.Integer(1),
            ["indent"] = OptionValue.Boolean(true)
        };

        // Act: create the rule both ways
        var created = CommentsIndentationRule.Descriptor.Create(none);
        var rejected = CommentsIndentationRule.Descriptor.Create(unknown);

        // Assert: the first creates the rule, the second reports both options
        Assert.Empty(created.Problems);
        Assert.Equal("comments-indentation", Assert.IsType<CommentsIndentationRule>(created.Rule).Id);
        Assert.Equal("comments-indentation", CommentsIndentationRule.Descriptor.Id);
        Assert.Null(rejected.Rule);
        Assert.Equal(["indent", "min-spaces-from-content"], rejected.Problems.Select(p => p.OptionName).Order(StringComparer.Ordinal));
        Assert.All(rejected.Problems, p => Assert.Contains("unknown option", p.Message, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that a null document is rejected when the rule is called, not when the findings are read.
    /// </summary>
    [Fact]
    public void CommentsIndentationRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: the rule
        var rule = CreateRule();

        // Act and assert: the call throws without enumerating the result
        var exception = Assert.Throws<ArgumentNullException>(() => rule.Check(null!));
        Assert.Equal("document", exception.ParamName);
    }

    /// <summary>
    ///     Analyzes a text with the rule.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The fixes.</returns>
    private static List<RuleFix> Analyze(string text) => RuleFixing.Analyze(CommentsIndentationRule.Descriptor, text);

    /// <summary>
    ///     Validates that a comment moves to the nearer of the indentation of the content before and after it.
    /// </summary>
    [Theory]
    [InlineData("a:\n  b: 1\n   # c\nc: 2\n", "a:\n  b: 1\n  # c\nc: 2\n")]
    [InlineData("a:\n  b: 1\n    # c\nc: 2\n", "a:\n  b: 1\n  # c\nc: 2\n")]
    [InlineData("a:\n  b: 1\n # c\nc: 2\n", "a:\n  b: 1\n# c\nc: 2\n")]
    [InlineData("a:\n    b: 1\n  # c\n    d: 2\n", "a:\n    b: 1\n    # c\n    d: 2\n")]
    [InlineData("a:\n    b: 1\n   # c\nz: 2\n", "a:\n    b: 1\n    # c\nz: 2\n")]
    public void CommentsIndentationRule_Analyze_MisindentedComment_MovesToTheNearerAcceptedIndentation(string text, string expected)
    {
        // Arrange: a comment between content with different indentation

        // Act: analyze
        var fixes = Analyze(text);

        // Assert: the text after the edits
        Assert.Equal(expected, RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that, when both accepted indentations are as near, the comment takes the indentation of the
    ///     content after it, and that the edit replaces the whole indentation.
    /// </summary>
    [Fact]
    public void CommentsIndentationRule_Analyze_Tie_TakesTheIndentationOfTheNextContent()
    {
        // Arrange: a comment at indentation one between content at two before it and zero after it
        const string text = "a:\n  b: 1\n # c\nc: 2\n";

        // Act: analyze
        var fix = Assert.Single(Analyze(text));

        // Assert: the finding is at the number sign and the edit replaces the indentation by the next one (none)
        Assert.Equal(new RuleFinding(3, 2, NotIndented), fix.Finding);
        Assert.Equal([TextEdit.Replace(10, 11, string.Empty)], fix.Edits);
    }

    /// <summary>
    ///     Validates the exact edit when the nearer indentation is the one of the content before the comment.
    /// </summary>
    [Fact]
    public void CommentsIndentationRule_Analyze_NearerPreviousContent_ReplacesTheIndentationByThePreviousOne()
    {
        // Arrange: a comment at indentation three between content at two before it and zero after it
        const string text = "a:\n  b: 1\n   # c\nc: 2\n";

        // Act: analyze
        var fix = Assert.Single(Analyze(text));

        // Assert: the three spaces are replaced by two
        Assert.Equal([TextEdit.Replace(10, 13, "  ")], fix.Edits);
    }

    /// <summary>
    ///     Validates that the fix of a comment at the end of a text that has no final line break adds the line
    ///     break and indents the comment as it would be with it, because the content after the comment is the end
    ///     of the text, which would move with the comment.
    /// </summary>
    [Theory]
    [InlineData("a: 1\n  # c", "a: 1\n# c\n")]
    [InlineData("a:\n  b: 1\n   # c", "a:\n  b: 1\n  # c\n")]
    [InlineData("a:\n  b: 1\n# c", "a:\n  b: 1\n# c\n")]
    public void CommentsIndentationRule_Analyze_CommentAtEndWithoutFinalLineBreak_AddsTheLineBreak(string text, string expected)
    {
        // Arrange: a comment that is the last line of a text that does not end with a line break

        // Act: analyze with the line feed as the line break of the document
        var fixes = Analyze(text);

        // Assert: the comment is reported and the fix gives the text with the line break and the comment indented
        var fix = Assert.Single(fixes);
        Assert.Equal(text.Count(c => c == '\n') + 1, fix.Finding.Line);
        Assert.Equal(expected, RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that consecutive comments are fixed to the indentation of the first of them in one pass.
    /// </summary>
    [Fact]
    public void CommentsIndentationRule_Analyze_ConsecutiveComments_FollowTheFirstOne()
    {
        // Arrange: two comment lines of different wrong indentation between content
        const string text = "a:\n  b: 1\n # c1\n    # c2\nc: 2\n";

        // Act: analyze
        var fixes = Analyze(text);

        // Assert: both are reported, and both are fixed at once: the first moves to the next content, the second
        // follows where the first goes
        Assert.Equal([3, 4], fixes.Select(f => f.Finding.Line));
        Assert.Equal("a:\n  b: 1\n# c1\n# c2\nc: 2\n", RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that the comments after a comment that moves move with it, although they are not reported
    ///     themselves, and that the move is part of the fix of the first comment.
    /// </summary>
    [Fact]
    public void CommentsIndentationRule_Analyze_CommentsThatFollowAMovedComment_MoveWithIt()
    {
        // Arrange: three comments with the same wrong indentation
        const string text = "a:\n  b: 1\n # c1\n # c2\n # c3\nc: 2\n";

        // Act: analyze
        var fixes = Analyze(text);

        // Assert: only the first is reported, and its fix moves all three
        Assert.Equal([3], fixes.Select(f => f.Finding.Line));
        Assert.Equal("a:\n  b: 1\n# c1\n# c2\n# c3\nc: 2\n", RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that a reported comment that is already where the comment before it goes has a fix that
    ///     changes nothing.
    /// </summary>
    [Fact]
    public void CommentsIndentationRule_Analyze_CommentAlreadyWhereTheFirstGoes_IsReportedAndStays()
    {
        // Arrange: the first comment is nearer to the content before it, the second is already there
        const string text = "a:\n  b:\n    c: 1\n   # c1\n    # c2\nd: 2\n";

        // Act: analyze
        var fixes = Analyze(text);

        // Assert: both are reported, and the text after the fixes has them both at the content before
        Assert.Equal([4, 5], fixes.Select(f => f.Finding.Line));
        Assert.Equal("a:\n  b:\n    c: 1\n    # c1\n    # c2\nd: 2\n", RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that comments that are indented like the content before or after them, an inline comment, and
    ///     the first comment after a block scalar have no fix.
    /// </summary>
    [Theory]
    [InlineData("a:\n  b: 1\n  # c\nc: 2\n")]
    [InlineData("a:\n  b: 1\n# c\nc: 2\n")]
    [InlineData("a: 1\n   # no content after it\n")]
    [InlineData("a:\n  b: 1 # inline\nc: 2\n")]
    [InlineData("a: |\n    x\n  # after block scalar\nb: 1\n")]
    [InlineData("# first\na: 1\n")]
    [InlineData("a: 1\n# last\n")]
    [InlineData("")]
    public void CommentsIndentationRule_Analyze_AcceptedComment_ReturnsNoFixes(string text)
    {
        // Arrange: comments with an accepted indentation, or exempt ones

        // Act: analyze
        var fixes = Analyze(text);

        // Assert: nothing (the last comment is judged against the end of the stream, which has indentation 0)
        Assert.All(fixes, f => Assert.Equal(NotIndented, f.Finding.Message));
        Assert.Equal(text == "a: 1\n   # no content after it\n" ? 1 : 0, fixes.Count);
    }

    /// <summary>
    ///     Validates that the second comment after a block scalar is not exempt.
    /// </summary>
    [Fact]
    public void CommentsIndentationRule_Analyze_SecondCommentAfterBlockScalar_IsChecked()
    {
        // Arrange: a block scalar followed by two comments, the second one indented differently from the first
        const string text = "a: |\n    x\n  # one\n # two\nb: 1\n";

        // Act: analyze
        var fixes = Analyze(text);

        // Assert: the first comment is exempt, the second one is checked and moved to the content after it
        var fix = Assert.Single(fixes);
        Assert.Equal(4, fix.Finding.Line);
        Assert.Equal("a: |\n    x\n  # one\n# two\nb: 1\n", RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates the contract of a fixable rule: layout phase, no relaxation, and null arguments rejected.
    /// </summary>
    [Fact]
    public void CommentsIndentationRule_Analyze_Contract_PhaseRelaxationAndNullArguments()
    {
        // Arrange: the rule and a document
        var rule = RuleFixing.Create(CommentsIndentationRule.Descriptor);
        var document = SourceDocument.Create("a: 1\n");

        // Act and assert: phase, relaxation, and the named null arguments
        Assert.Equal(FixPhase.Layout, rule.Phase);
        Assert.Equal(DataRelaxation.None, rule.Relaxation);
        Assert.Equal(RuleFixability.Full, CommentsIndentationRule.Descriptor.Fixability);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Analyze(null!, FixContext.Default)).ParamName);
        Assert.Equal("context", Assert.Throws<ArgumentNullException>(() => rule.Analyze(document, null!)).ParamName);
    }

    /// <summary>
    ///     Validates that the fix re-indents comments end to end, until they all comply.
    /// </summary>
    [Theory]
    [InlineData("a:\n  b: 1\n   # c\nc: 2\n", "a:\n  b: 1\n  # c\nc: 2\n")]
    [InlineData("a:\n  b: 1\n # c\nc: 2\n", "a:\n  b: 1\n# c\nc: 2\n")]
    [InlineData("a:\r\n  b: 1\r\n # c\r\nc: 2\r\n", "a:\r\n  b: 1\r\n# c\r\nc: 2\r\n")]
    [InlineData("a:\n  b: 1\n # c1\n    # c2\nc: 2\n", "a:\n  b: 1\n# c1\n# c2\nc: 2\n")]
    [InlineData("  # top\na: 1\n", "# top\na: 1\n")]
    [InlineData("a: 1\n---\n  # top\nb: 2\n", "a: 1\n---\n# top\nb: 2\n")]
    [InlineData("- a\n - # no\n", "- a\n - # no\n")]
    [InlineData("- a\n # c\n- b\n", "- a\n# c\n- b\n")]
    [InlineData("a: [1,\n  # c\n  2]\n", "a: [1,\n  # c\n  2]\n")]
    [InlineData("a: |\n    x\n  # exempt\nb: 1\n", "a: |\n    x\n  # exempt\nb: 1\n")]
    [InlineData("a: \"x\n # not a comment\"\n", "a: \"x\n # not a comment\"\n")]
    [InlineData("", "")]
    public void CommentsIndentationRule_Fix_Comments_AreReindented(string text, string expected)
    {
        // Arrange: comments in block mappings and sequences, in several documents, and in scalars

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(text, "comments-indentation");

        // Assert: the comments are indented like the content, and nothing remains
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that a rule disabled by a directive and a document with a syntax error are not changed.
    /// </summary>
    [Theory]
    [InlineData("# yamllint disable rule:comments-indentation\na:\n  b: 1\n # c\nc: 2\n")]
    [InlineData("a: [1\n # c\n")]
    public void CommentsIndentationRule_Fix_DisabledOrSyntaxError_LeavesTheTextUnchanged(string text)
    {
        // Arrange: a region where the rule is disabled, or a syntax error

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "comments-indentation");

        // Assert: unchanged
        Assert.Equal(text, fixedFile.FixedText);
    }
}
