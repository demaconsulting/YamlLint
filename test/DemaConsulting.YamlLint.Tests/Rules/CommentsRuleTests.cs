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
///     Unit tests for <see cref="CommentsRule"/>.
/// </summary>
/// <remarks>
///     The expected findings are the output of yamllint 1.38 for the same texts, except where a test says that the
///     rule differs. Documents are built from lines where line endings and a missing final line feed matter.
///     Directive comments are applied by the linting engine, not by the rule; the engine tests cover them.
/// </remarks>
public class CommentsRuleTests
{
    /// <summary>
    ///     The message for a comment without a space after its number signs.
    /// </summary>
    private const string MissingSpace = "missing starting space in comment";

    /// <summary>
    ///     Creates the rule from the given options.
    /// </summary>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The creation result.</returns>
    private static RuleCreation Create(params (string Name, OptionValue Value)[] options) =>
        CommentsRule.Descriptor.Create(options.ToDictionary(o => o.Name, o => o.Value));

    /// <summary>
    ///     Checks a text with a rule created with the given options.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string text, params (string Name, OptionValue Value)[] options) =>
        [.. Create(options).Rule!.Check(SourceDocument.Create(text))];

    /// <summary>
    ///     Builds the message for too few spaces before a comment.
    /// </summary>
    /// <param name="expected">The expected number of spaces.</param>
    /// <returns>The message.</returns>
    private static string TooFew(int expected) => $"too few spaces before comment: expected {expected}";

    /// <summary>
    ///     Validates that a comment whose number signs are not followed by a space is reported at the first
    ///     character after the number signs.
    /// </summary>
    [Theory]
    [InlineData("#x\n", 1, 2)]
    [InlineData("##x\n", 1, 3)]
    [InlineData("###x\n", 1, 4)]
    [InlineData("a: 1\n#!x\n", 2, 2)]
    [InlineData("#:\n", 1, 2)]
    [InlineData("#\tx\n", 1, 2)]
    [InlineData("#\u00e9\n", 1, 2)]
    [InlineData("a: 1  #x\n", 1, 8)]
    [InlineData("#c", 1, 2)]
    [InlineData("a: 1\n#c", 2, 2)]
    public void CommentsRule_Check_MissingStartingSpace_ReportsAfterTheNumberSigns(string text, int line, int column)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding at the first character after the number signs
        Assert.Equal([new RuleFinding(line, column, MissingSpace)], findings);
    }

    /// <summary>
    ///     Validates that a comment that is empty, or whose number signs are followed by a space, is not reported.
    /// </summary>
    [Theory]
    [InlineData("#\n")]
    [InlineData("##\n")]
    [InlineData("# x\n")]
    [InlineData("## x\n")]
    [InlineData("### x\n")]
    [InlineData("#  x\n")]
    [InlineData("# \n")]
    [InlineData("#")]
    [InlineData("a: 1  # c\n")]
    [InlineData("a: 1  #\n")]
    public void CommentsRule_Check_StartingSpaceOrNothing_ReportsNothing(string text)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a shebang at the first column of the first line is not reported by default.
    /// </summary>
    [Theory]
    [InlineData("#!/bin/sh\na: 1\n")]
    [InlineData("#!\n")]
    [InlineData("#!x\n")]
    public void CommentsRule_Check_ShebangOnFirstLine_IsIgnoredByDefault(string text)
    {
        // Arrange: the text under test, whose first comment is a shebang
        var comments = SourceDocument.Create(text).Tokens.Comments;

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the scanner sees the shebang as a comment, and the rule does not report it
        Assert.StartsWith("#!", Assert.Single(comments).Text, StringComparison.Ordinal);
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a number sign and an exclamation mark are reported anywhere but at the first column of
    ///     the first line.
    /// </summary>
    [Theory]
    [InlineData(" #!/bin/sh\na: 1\n", 1, 3)]
    [InlineData("a: 1\n#!/bin/sh\n", 2, 2)]
    [InlineData("---\n#!x\n", 2, 2)]
    [InlineData("\n#!x\n", 2, 2)]
    public void CommentsRule_Check_ShebangElsewhere_IsReported(string text, int line, int column)
    {
        // Arrange: the text under test, whose comment starts with a number sign and an exclamation mark
        var comment = Assert.Single(SourceDocument.Create(text).Tokens.Comments);

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the comment is reported like any comment without a starting space
        Assert.StartsWith("#!", comment.Text, StringComparison.Ordinal);
        Assert.Equal([new RuleFinding(line, column, MissingSpace)], findings);
    }

    /// <summary>
    ///     Validates that a shebang is reported when the option that ignores it is off.
    /// </summary>
    [Theory]
    [InlineData("#!/bin/sh\n", 1, 2)]
    [InlineData("#!x\n", 1, 2)]
    [InlineData(" #!/bin/sh\n", 1, 3)]
    public void CommentsRule_Check_IgnoreShebangsOff_ReportsShebang(string text, int line, int column)
    {
        // Arrange: the option that ignores shebangs is off
        var option = ("ignore-shebangs", OptionValue.Boolean(false));

        // Act: check
        var findings = Check(text, option);

        // Assert: the shebang is reported
        Assert.Equal([new RuleFinding(line, column, MissingSpace)], findings);
    }

    /// <summary>
    ///     Validates that the starting space is not required when the option is off, and that the spaces before an
    ///     inline comment are still checked.
    /// </summary>
    [Fact]
    public void CommentsRule_Check_RequireStartingSpaceOff_DoesNotRequireTheSpace()
    {
        // Arrange: comments without a starting space, one of them inline and too close
        var text = Yaml.Lines("#x", "##y", "#!/bin/sh", "a: 1 #z");

        // Act: check with the option off
        var findings = Check(text, ("require-starting-space", OptionValue.Boolean(false)));

        // Assert: only the spaces before the inline comment are reported
        Assert.Equal([new RuleFinding(4, 6, TooFew(2))], findings);
    }

    /// <summary>
    ///     Validates that a comment that follows content by fewer spaces than the minimum is reported at the number
    ///     sign.
    /// </summary>
    [Theory]
    [InlineData("a: 1 # c\n", 1, 6)]
    [InlineData("--- # c\na: 1\n", 1, 5)]
    [InlineData("- # c\n  a\n", 1, 3)]
    [InlineData("? # d\n  a\n: b\n", 1, 3)]
    [InlineData("[a, # c\n b]\n", 1, 5)]
    [InlineData("%YAML 1.2 # c\n---\na: 1\n", 1, 11)]
    [InlineData("a: x # y\n", 1, 6)]
    [InlineData("a: x\n  y # c\n", 2, 5)]
    [InlineData("a: 'x\n  y' # c\n", 2, 6)]
    [InlineData("a: &x 1 # c\n", 1, 9)]
    [InlineData("a: *x # c\n", 1, 7)]
    [InlineData("a: !t 1 # c\n", 1, 9)]
    [InlineData("a: {b: 1} # c\n", 1, 11)]
    [InlineData("a: [1] # c\n", 1, 8)]
    [InlineData("a: [1, # c\n 2]\n", 1, 8)]
    [InlineData("a: {b: 1, # c\n c: 2}\n", 1, 11)]
    [InlineData("%TAG ! tag:x,2000: # c\n---\na: 1\n", 1, 20)]
    [InlineData("a: 1\n... # c\n", 2, 5)]
    [InlineData("a: 1 #\n", 1, 6)]
    [InlineData("a: 1 ##\n", 1, 6)]
    public void CommentsRule_Check_InlineCommentTooClose_ReportsAtTheNumberSign(string text, int line, int column)
    {
        // Arrange: the text under test, in which the comment follows its content by one space

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding at the number sign, naming the default minimum
        Assert.Equal([new RuleFinding(line, column, TooFew(2))], findings);
    }

    /// <summary>
    ///     Validates that an inline comment at the required distance, and the text that only looks like an inline
    ///     comment, are not reported.
    /// </summary>
    [Theory]
    [InlineData("a: 1  # c\n")]
    [InlineData("a: 1   # c\n")]
    [InlineData("a: 1  # c  \n")]
    [InlineData("---  # c\na: 1\n")]
    [InlineData("a: 1\n...  # c\n")]
    [InlineData("a: 1\n---   # c\nb: 2\n")]
    [InlineData("a: 1# c\n")]
    [InlineData("a: x#y\n")]
    public void CommentsRule_Check_InlineCommentFarEnough_ReportsNothing(string text)
    {
        // Arrange: the text under test

        // Act: check with the defaults, and with the default minimum given explicitly
        var byDefault = Check(text);
        var explicitly = Check(text, ("min-spaces-from-content", OptionValue.Integer(2)));

        // Assert: nothing is reported either way
        Assert.Empty(byDefault);
        Assert.Empty(explicitly);
    }

    /// <summary>
    ///     Validates the minimum number of spaces: the option sets it, a gap equal to it is accepted, and -1
    ///     switches the check off.
    /// </summary>
    [Theory]
    [InlineData(-1, 1, 0)]
    [InlineData(-1, 3, 0)]
    [InlineData(0, 1, 0)]
    [InlineData(1, 1, 0)]
    [InlineData(1, 2, 0)]
    [InlineData(2, 1, 1)]
    [InlineData(2, 2, 0)]
    [InlineData(2, 3, 0)]
    [InlineData(3, 2, 1)]
    [InlineData(3, 3, 0)]
    [InlineData(5, 4, 1)]
    [InlineData(5, 5, 0)]
    public void CommentsRule_Check_MinSpacesFromContent_SetsTheMinimum(int minimum, int spaces, int expected)
    {
        // Arrange: a comment with the given number of spaces before it
        var text = "a: 1" + Yaml.Spaces(spaces) + "# c\n";

        // Act: check with the minimum
        var findings = Check(text, ("min-spaces-from-content", OptionValue.Integer(minimum)));

        // Assert: reported only when the spaces are fewer than the minimum, with the minimum in the message
        Assert.Equal(expected, findings.Count);
        Assert.All(findings, f => Assert.Equal(new RuleFinding(1, 5 + spaces, TooFew(minimum)), f));
    }

    /// <summary>
    ///     Validates that a comment on a line of its own is not checked for the spaces before it, whatever the
    ///     minimum is.
    /// </summary>
    [Theory]
    [InlineData("a: 1\n# c\n")]
    [InlineData("  # c\n")]
    [InlineData("a:\n  # c\n  b: 1\n")]
    [InlineData("a: |\n  x\n# c\n")]
    public void CommentsRule_Check_CommentOnItsOwnLine_HasNoSpacesBeforeIt(string text)
    {
        // Arrange: the text under test and a large minimum
        var option = ("min-spaces-from-content", OptionValue.Integer(20));

        // Act: check
        var findings = Check(text, option);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a number sign inside a scalar is not a comment, and that a comment in the header of a
    ///     block scalar is not a comment of the document.
    /// </summary>
    [Theory]
    [InlineData("a: 'x # y'\n")]
    [InlineData("a: \"x # y\"\n")]
    [InlineData("a: x#y\n")]
    [InlineData("a: |\n  # x\n  #y\n")]
    [InlineData("a: >\n  #x\n")]
    [InlineData("a: | # c\n  x\n")]
    [InlineData("a: |  #c\n  x\n")]
    [InlineData("a: >-  #c\n  x\n")]
    [InlineData("a: x\n  y#z\n")]
    [InlineData("a: 'x\n  #y'\n")]
    [InlineData("a: |\n  x # y\n")]
    public void CommentsRule_Check_NumberSignInScalar_IsNotAComment(string text)
    {
        // Arrange: the text under test, which the scanner reads without a comment
        var comments = SourceDocument.Create(text).Tokens.Comments;

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: there is no comment, and nothing is reported
        Assert.Empty(comments);
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a comment after a block scalar is checked like any other comment.
    /// </summary>
    [Theory]
    [InlineData("a: |\n  x\n#y\n", 3, 2)]
    [InlineData("a: >\n  x\n#y\n", 3, 2)]
    [InlineData("a: |\n  x\n #y\n", 3, 3)]
    [InlineData("a: |+\n  x\n\n#y\n", 4, 2)]
    [InlineData("a: |\n  x # y\n#z\n", 3, 2)]
    [InlineData("a:\n  - |\n    x\n  #y\n  - z\n", 4, 4)]
    public void CommentsRule_Check_CommentAfterBlockScalar_ChecksTheStartingSpace(string text, int line, int column)
    {
        // Arrange: the text under test, in which the comment is not part of the scalar
        var comment = Assert.Single(SourceDocument.Create(text).Tokens.Comments);

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the comment follows the block scalar, and the missing space is reported
        Assert.True(comment.FollowsBlockScalar);
        Assert.Equal([new RuleFinding(line, column, MissingSpace)], findings);
    }

    /// <summary>
    ///     Validates that both findings of one comment are reported, the spaces before it first.
    /// </summary>
    [Fact]
    public void CommentsRule_Check_BothViolations_ReportsSpacesBeforeThenStartingSpace()
    {
        // Arrange: an inline comment that is too close and has no starting space, and one that has both with
        // number signs
        var text = Yaml.Lines("a: 1 #c", "b: 2 ##d");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: for each comment the number sign first, then the character after the number signs
        Assert.Equal(
            [
                new RuleFinding(1, 6, TooFew(2)),
                new RuleFinding(1, 7, MissingSpace),
                new RuleFinding(2, 6, TooFew(2)),
                new RuleFinding(2, 8, MissingSpace)
            ],
            findings);
    }

    /// <summary>
    ///     Validates that comments in every part of a document are found, and reported in text order.
    /// </summary>
    [Fact]
    public void CommentsRule_Check_SeveralComments_ReportsEachInTextOrder()
    {
        // Arrange: comments at the start, between entries, in a flow collection, and at the end
        var text = Yaml.Lines("#a", "k: [1, #b", "  2]", "#c", "m: 3");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: every comment is reported, in text order
        Assert.Equal(
            [
                new RuleFinding(1, 2, MissingSpace),
                new RuleFinding(2, 8, TooFew(2)),
                new RuleFinding(2, 9, MissingSpace),
                new RuleFinding(4, 2, MissingSpace)
            ],
            findings);
    }

    /// <summary>
    ///     Validates that every document of a stream is checked.
    /// </summary>
    [Fact]
    public void CommentsRule_Check_SeveralDocuments_ChecksEachOne()
    {
        // Arrange: comments in the first and the second document
        var text = Yaml.Lines("---", "a: 1", "# c", "---", "#d", "b: 2 # e", "...");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the comment without a starting space and the close inline comment are reported
        Assert.Equal([new RuleFinding(5, 2, MissingSpace), new RuleFinding(6, 6, TooFew(2))], findings);
    }

    /// <summary>
    ///     Validates that carriage return line feed endings give the same findings as line feed endings.
    /// </summary>
    [Fact]
    public void CommentsRule_Check_CrlfAndLf_GiveSameFindings()
    {
        // Arrange: the same lines with both line endings
        string[] lines = ["a: 1 #c", "# x", "b: 2 # y  ", "#z"];

        // Act: check both
        var lf = Check(Yaml.Lines(lines));
        var crlf = Check(Yaml.LinesCrlf(lines));

        // Assert: the same findings, which are not empty
        Assert.Equal(lf, crlf);
        Assert.Equal(
            [
                new RuleFinding(1, 6, TooFew(2)),
                new RuleFinding(1, 7, MissingSpace),
                new RuleFinding(3, 6, TooFew(2)),
                new RuleFinding(4, 2, MissingSpace)
            ],
            lf);
    }

    /// <summary>
    ///     Validates that text that is empty, or has no comment, is not reported.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("a: 1\n")]
    [InlineData("---\n")]
    [InlineData("- a\n- b: [c, d]\n")]
    public void CommentsRule_Check_TextWithoutComments_ReportsNothing(string text)
    {
        // Arrange: a rule with the defaults, and a document that has no comment
        var rule = Create().Rule!;
        var document = SourceDocument.Create(text);

        // Act: check the document
        var findings = rule.Check(document);

        // Assert: there is no comment, and nothing is reported
        Assert.Empty(document.Tokens.Comments);
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a comment on the last line of a text without a final line break is checked like one with
    ///     it. This differs from yamllint 1.38, which does not check an inline comment on the last line then.
    /// </summary>
    [Fact]
    public void CommentsRule_Check_InlineCommentOnLastLineWithoutLineBreak_IsChecked()
    {
        // Arrange: an inline comment on the last line, without a final line feed
        var text = "a: 1 #c";

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: both findings are reported
        Assert.Equal([new RuleFinding(1, 6, TooFew(2)), new RuleFinding(1, 7, MissingSpace)], findings);
    }

    /// <summary>
    ///     Validates that the columns count code points, so that characters outside the Basic Multilingual Plane
    ///     do not shift a finding.
    /// </summary>
    [Fact]
    public void CommentsRule_Check_AstralCharacters_ReportCodePointColumns()
    {
        // Arrange: an astral character before an inline comment, and one after the number sign of another
        var text = Yaml.Lines("a: \U0001F600 #c", "#\U0001F600x");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the columns are those of the code points
        Assert.Equal(
            [new RuleFinding(1, 6, TooFew(2)), new RuleFinding(1, 7, MissingSpace), new RuleFinding(2, 2, MissingSpace)],
            findings);
    }

    /// <summary>
    ///     Validates that a syntax error does not stop the rule from checking the comments before the error.
    /// </summary>
    [Fact]
    public void CommentsRule_Check_TextWithSyntaxError_ChecksCommentsBeforeTheError()
    {
        // Arrange: a comment, entries, and a quoted scalar that is never closed
        var text = Yaml.Lines("a: 1 #c", "b: 2", "c: 'x");
        Assert.NotNull(SourceDocument.Create(text).Tokens.Failure);

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the findings before the error are reported
        Assert.Equal([new RuleFinding(1, 6, TooFew(2)), new RuleFinding(1, 7, MissingSpace)], findings);
    }

    /// <summary>
    ///     Validates that a failure before any token was settled leaves nothing to check and does not throw.
    /// </summary>
    [Theory]
    [InlineData("#c\n'x\n")]
    [InlineData("'x # c\n")]
    public void CommentsRule_Check_FailureBeforeContent_ReportsNothing(string text)
    {
        // Arrange: a text on which the scanner fails before it has settled the first tokens
        Assert.NotNull(SourceDocument.Create(text).Tokens.Failure);

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported and nothing is thrown
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the option defaults are accepted and that the rule has its identifier.
    /// </summary>
    [Fact]
    public void CommentsRule_Create_NoOptions_CreatesRuleWithId()
    {
        // Arrange: no options

        // Act: create the rule
        var creation = Create();

        // Assert: a rule with the identifier and no problems
        Assert.Empty(creation.Problems);
        Assert.Equal("comments", Assert.IsType<CommentsRule>(creation.Rule).Id);
        Assert.Equal("comments", CommentsRule.Descriptor.Id);
    }

    /// <summary>
    ///     Validates the default of <c>require-starting-space</c>: the starting space is required.
    /// </summary>
    [Fact]
    public void CommentsRule_Check_NoOptions_UsesTheDefaults()
    {
        // Arrange: a comment without a starting space
        const string text = "#x\n";

        // Act: check with the defaults, and with the default given explicitly
        var byDefault = Check(text);
        var explicitly = Check(text, ("require-starting-space", OptionValue.Boolean(true)));

        // Assert: the same finding either way
        Assert.Equal([new RuleFinding(1, 2, MissingSpace)], byDefault);
        Assert.Equal(byDefault, explicitly);
    }

    /// <summary>
    ///     Validates the default of <c>ignore-shebangs</c>: a shebang on the first line is accepted.
    /// </summary>
    [Fact]
    public void CommentsRule_Check_NoOptions_IgnoresShebangs()
    {
        // Arrange: a shebang on the first line
        var text = Yaml.Lines("#!/bin/sh", "a: 1");

        // Act: check with the defaults, and with the default given explicitly
        var byDefault = Check(text);
        var explicitly = Check(text, ("ignore-shebangs", OptionValue.Boolean(true)));

        // Assert: nothing is reported either way
        Assert.Empty(byDefault);
        Assert.Empty(explicitly);
    }

    /// <summary>
    ///     Validates the default of <c>min-spaces-from-content</c>: two spaces are required before an inline comment.
    /// </summary>
    [Fact]
    public void CommentsRule_Check_NoOptions_RequiresTwoSpacesFromContent()
    {
        // Arrange: comments one and two spaces from content
        var text = Yaml.Lines("a: 1 # c", "b: 2  # d");

        // Act: check with the defaults, and with the default given explicitly
        var byDefault = Check(text);
        var explicitly = Check(text, ("min-spaces-from-content", OptionValue.Integer(2)));

        // Assert: only the first comment is reported either way
        Assert.Equal([new RuleFinding(1, 6, TooFew(2))], byDefault);
        Assert.Equal(byDefault, explicitly);
    }

    /// <summary>
    ///     Validates that a value of the wrong kind is reported with the option name and that no rule is created.
    /// </summary>
    [Theory]
    [InlineData("require-starting-space", "integer")]
    [InlineData("require-starting-space", "text")]
    [InlineData("require-starting-space", "quoted")]
    [InlineData("require-starting-space", "list")]
    [InlineData("ignore-shebangs", "integer")]
    [InlineData("ignore-shebangs", "text")]
    [InlineData("ignore-shebangs", "quoted")]
    [InlineData("ignore-shebangs", "list")]
    [InlineData("min-spaces-from-content", "boolean")]
    [InlineData("min-spaces-from-content", "text")]
    [InlineData("min-spaces-from-content", "quoted")]
    [InlineData("min-spaces-from-content", "list")]
    public void CommentsRule_Create_OptionOfWrongKind_ReportsOptionProblem(string option, string kind)
    {
        // Arrange: a value that the option cannot accept
        OptionValue value = kind switch
        {
            "boolean" => OptionValue.Boolean(true),
            "integer" => OptionValue.Integer(1),
            "text" => OptionValue.Text("yes"),
            "quoted" => OptionValue.Text("1"),
            _ => OptionValue.List(["1"])
        };

        // Act: create the rule
        var creation = Create((option, value));

        // Assert: no rule, and one problem that names the option
        Assert.Null(creation.Rule);
        var problem = Assert.Single(creation.Problems);
        Assert.Equal(option, problem.OptionName);
        Assert.Contains($"option \"{option}\" must be ", problem.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the minimum below -1 is rejected and that -1 and larger values are accepted.
    /// </summary>
    [Theory]
    [InlineData(-2, false)]
    [InlineData(int.MinValue, false)]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(int.MaxValue, true)]
    public void CommentsRule_Create_MinSpacesRange_RejectsBelowMinusOne(int value, bool accepted)
    {
        // Arrange: a whole number at, below, or above the lower bound

        // Act: create the rule
        var creation = Create(("min-spaces-from-content", OptionValue.Integer(value)));

        // Assert: accepted from -1, otherwise a problem that names the option
        if (accepted)
        {
            Assert.Empty(creation.Problems);
            Assert.NotNull(creation.Rule);
        }
        else
        {
            Assert.Null(creation.Rule);
            var problem = Assert.Single(creation.Problems);
            Assert.Equal("min-spaces-from-content", problem.OptionName);
            Assert.Equal("option \"min-spaces-from-content\" must be a whole number at least -1", problem.Message);
        }
    }

    /// <summary>
    ///     Validates that an unknown option is reported together with an invalid one.
    /// </summary>
    [Fact]
    public void CommentsRule_Create_UnknownAndInvalidOptions_AreReportedTogether()
    {
        // Arrange: an unknown option, an invalid minimum, and an invalid boolean
        var creation = Create(
            ("max-spaces-before", OptionValue.Integer(1)),
            ("min-spaces-from-content", OptionValue.Integer(-5)),
            ("ignore-shebangs", OptionValue.Text("no")));

        // Act and assert: no rule, and all three options are named
        Assert.Null(creation.Rule);
        Assert.Equal(
            ["ignore-shebangs", "max-spaces-before", "min-spaces-from-content"],
            creation.Problems.Select(p => p.OptionName).Order(StringComparer.Ordinal));
        Assert.Contains(
            "the allowed options are: require-starting-space, ignore-shebangs, min-spaces-from-content",
            creation.Problems.First(p => p.OptionName == "max-spaces-before").Message);
    }

    /// <summary>
    ///     Validates that a null document is rejected when the rule is called, not when the findings are read.
    /// </summary>
    [Fact]
    public void CommentsRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: a rule with the defaults
        var rule = Create().Rule!;

        // Act and assert: the call throws without enumerating the result
        var exception = Assert.Throws<ArgumentNullException>(() => rule.Check(null!));
        Assert.Equal("document", exception.ParamName);
    }

    /// <summary>
    ///     Analyzes a text with a rule created with the given options.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="options">The options.</param>
    /// <returns>The fixes.</returns>
    private static List<RuleFix> Analyze(string text, params (string Name, OptionValue Value)[] options) =>
        RuleFixing.Analyze(CommentsRule.Descriptor, text, options);

    /// <summary>
    ///     Validates that the missing space after the number signs is inserted, with the exact edit.
    /// </summary>
    [Theory]
    [InlineData("#comment\n", 1)]
    [InlineData("##comment\n", 2)]
    [InlineData("###comment\n", 3)]
    [InlineData("a: 1\n#comment\n", 6)]
    [InlineData("#\tcomment\n", 1)]
    [InlineData("#!shebang\n#!second\n", 11)]
    public void CommentsRule_Analyze_MissingStartingSpace_InsertsItAfterTheNumberSigns(string text, int offset)
    {
        // Arrange: a comment without a space after its number signs

        // Act: analyze with the defaults
        var fixes = Analyze(text);

        // Assert: the last finding has one edit that inserts a space after the signs
        var fix = fixes[^1];
        Assert.Equal(MissingSpace, fix.Finding.Message);
        Assert.Equal([TextEdit.Insert(offset, " ")], fix.Edits);
    }

    /// <summary>
    ///     Validates that a comment that complies or has no text after the signs has no fix.
    /// </summary>
    [Theory]
    [InlineData("# comment\n")]
    [InlineData("#\n")]
    [InlineData("###\n")]
    [InlineData("##  comment\n")]
    [InlineData("a: 'x #y'\n")]
    [InlineData("a: |\n  #not a comment\n")]
    [InlineData("a: 1  # c\n")]
    [InlineData("")]
    public void CommentsRule_Analyze_Compliant_ReturnsNoFixes(string text)
    {
        // Arrange: comments that comply, and text that only looks like a comment

        // Act: analyze with the defaults
        var fixes = Analyze(text);

        // Assert: nothing
        Assert.Empty(fixes);
    }

    /// <summary>
    ///     Validates that the shebang on the first line is exempt by default and fixed when the exemption is off,
    ///     and that a shebang anywhere else is a comment like others.
    /// </summary>
    [Theory]
    [InlineData("#!/bin/sh\na: 1\n", true, "#!/bin/sh\na: 1\n")]
    [InlineData("#!/bin/sh\na: 1\n", false, "# !/bin/sh\na: 1\n")]
    [InlineData("a: 1\n#!/bin/sh\n", true, "a: 1\n# !/bin/sh\n")]
    [InlineData(" #!/bin/sh\na: 1\n", true, " # !/bin/sh\na: 1\n")]
    [InlineData("##!/bin/sh\na: 1\n", true, "## !/bin/sh\na: 1\n")]
    public void CommentsRule_Analyze_Shebang_IsFixedOnlyWhenNotExempt(string text, bool ignoreShebangs, string expected)
    {
        // Arrange: a shebang-like comment on the first line or elsewhere

        // Act: analyze with the option
        var fixes = Analyze(text, RuleFixing.Bool("ignore-shebangs", ignoreShebangs));

        // Assert: the text after the edits
        Assert.Equal(expected, RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates the boundary of <c>min-spaces-from-content</c>: the missing spaces are inserted in front of an
    ///     inline comment, and a comment at the limit is left alone.
    /// </summary>
    [Theory]
    [InlineData("a: 1 # c\n", 2, "a: 1  # c\n")]
    [InlineData("a: 1  # c\n", 2, "a: 1  # c\n")]
    [InlineData("a: 1   # c\n", 2, "a: 1   # c\n")]
    [InlineData("a: 1 # c\n", 1, "a: 1 # c\n")]
    [InlineData("a: 1 # c\n", 0, "a: 1 # c\n")]
    [InlineData("a: 1 # c\n", -1, "a: 1 # c\n")]
    [InlineData("a: 1 # c\n", 5, "a: 1     # c\n")]
    [InlineData("a: 1 # c\n", 3, "a: 1   # c\n")]
    [InlineData("a: 1\t# c\n", 2, "a: 1\t # c\n")]
    [InlineData("a: [1,2] # c\n", 2, "a: [1,2]  # c\n")]
    [InlineData("- a # c\n", 2, "- a  # c\n")]
    public void CommentsRule_Analyze_MinSpacesFromContent_AddsExactlyTheMissingSpaces(string text, int minSpaces, string expected)
    {
        // Arrange: an inline comment that is closer to the content than, at, or beyond the limit

        // Act: analyze with the limit
        var fixes = Analyze(text, RuleFixing.Int("min-spaces-from-content", minSpaces));

        // Assert: the text after the edits
        Assert.Equal(expected, RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that a comment on its own line is not checked for the distance from content.
    /// </summary>
    [Fact]
    public void CommentsRule_Analyze_OwnLineComment_HasNoDistanceFix()
    {
        // Arrange: an indented comment on a line of its own
        const string text = "a:\n  # c\n  b: 1\n";

        // Act: analyze with a large distance
        var fixes = Analyze(text, RuleFixing.Int("min-spaces-from-content", 9));

        // Assert: nothing
        Assert.Empty(fixes);
    }

    /// <summary>
    ///     Validates that an inline comment that lacks both the starting space and the distance gets two fixes with
    ///     edits at different offsets.
    /// </summary>
    [Fact]
    public void CommentsRule_Analyze_BothProblemsInOneComment_HaveTwoFixes()
    {
        // Arrange: a comment that is one space from the content and has no space after the sign
        const string text = "a: 1 #c\n";

        // Act: analyze with the defaults
        var fixes = Analyze(text);

        // Assert: the distance first, then the starting space, and the text is repaired
        Assert.Equal([TooFew(2), MissingSpace], fixes.Select(f => f.Finding.Message));
        Assert.Equal([TextEdit.Insert(5, " ")], fixes[0].Edits);
        Assert.Equal([TextEdit.Insert(6, " ")], fixes[1].Edits);
        Assert.Equal("a: 1  # c\n", RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that the starting space is not inserted when the option is off.
    /// </summary>
    [Fact]
    public void CommentsRule_Analyze_RequireStartingSpaceOff_InsertsNoSpaceAfterTheSigns()
    {
        // Arrange: a comment without a starting space
        const string text = "#comment\n";

        // Act: analyze with the option off
        var fixes = Analyze(text, RuleFixing.Bool("require-starting-space", false));

        // Assert: nothing
        Assert.Empty(fixes);
    }

    /// <summary>
    ///     Validates that offsets are UTF-16 offsets when a surrogate pair is in front of the comment.
    /// </summary>
    [Fact]
    public void CommentsRule_Analyze_SurrogatePairBeforeComment_UsesUtf16Offsets()
    {
        // Arrange: a value outside the basic plane followed by a comment that is one space away and has no starting space
        const string text = "a: \U0001F600 #c\n";

        // Act: analyze
        var fixes = Analyze(text);

        // Assert: spaces are inserted before the number sign and after it
        Assert.Equal("a: \U0001F600  # c\n", RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates the contract of a fixable rule: layout phase, no relaxation, and null arguments rejected.
    /// </summary>
    [Fact]
    public void CommentsRule_Analyze_Contract_PhaseRelaxationAndNullArguments()
    {
        // Arrange: the rule and a document
        var rule = RuleFixing.Create(CommentsRule.Descriptor);
        var document = SourceDocument.Create("a: 1\n");

        // Act and assert: phase, relaxation, and the named null arguments
        Assert.Equal(FixPhase.Layout, rule.Phase);
        Assert.Equal(DataRelaxation.None, rule.Relaxation);
        Assert.Equal(RuleFixability.Full, CommentsRule.Descriptor.Fixability);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Analyze(null!, FixContext.Default)).ParamName);
        Assert.Equal("context", Assert.Throws<ArgumentNullException>(() => rule.Analyze(document, null!)).ParamName);
    }

    /// <summary>
    ///     Validates that the fix repairs comments end to end.
    /// </summary>
    [Theory]
    [InlineData("#comment\na: 1\n", "# comment\na: 1\n")]
    [InlineData("##comment\r\na: 1\r\n", "## comment\r\na: 1\r\n")]
    [InlineData("a: 1 # c\n", "a: 1  # c\n")]
    [InlineData("a: 1 #c\n", "a: 1  # c\n")]
    [InlineData("a: 1\n---\nb: 2 #c\n", "a: 1\n---\nb: 2  # c\n")]
    [InlineData("a:\n  - x # c\n  - y #d\n", "a:\n  - x  # c\n  - y  # d\n")]
    [InlineData("a: |\n  #not a comment\n  x # also not\n", "a: |\n  #not a comment\n  x # also not\n")]
    [InlineData("a: \"x #y\"\n", "a: \"x #y\"\n")]
    [InlineData("a: [1, 2] #c\n", "a: [1, 2]  # c\n")]
    [InlineData("#!/bin/sh\na: 1\n", "#!/bin/sh\na: 1\n")]
    [InlineData("# only comment", "# only comment")]
    [InlineData("", "")]
    public void CommentsRule_Fix_Comments_AreRepaired(string text, string expected)
    {
        // Arrange: comments on their own lines and behind content, in block, flow, and several documents

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(text, "comments");

        // Assert: the comments are repaired, and nothing remains
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
        Assert.Empty(fixedFile.RefusedFixes);
    }

    /// <summary>
    ///     Validates that the options are honored by the fix end to end.
    /// </summary>
    [Fact]
    public void CommentsRule_Fix_Options_AreHonored()
    {
        // Arrange: a shebang, a comment without a starting space, and a comment close to its content
        const string text = "#!/bin/sh\n#c\na: 1 # d\n";

        // Act: fix with the shebang not exempt, one space from content, and the starting space required
        var fixedFile = FixSupport.FixOnly(
            text,
            "comments",
            RuleFixing.Bool("ignore-shebangs", false),
            RuleFixing.Int("min-spaces-from-content", 1));

        // Assert: the shebang is fixed, the content distance of one is accepted
        Assert.Equal("# !/bin/sh\n# c\na: 1 # d\n", fixedFile.FixedText);
    }

    /// <summary>
    ///     Validates that a rule disabled by a directive and a document with a syntax error are not changed.
    /// </summary>
    [Theory]
    [InlineData("# yamllint disable rule:comments\n#c\na: 1 #d\n")]
    [InlineData("a: [1 #c\n")]
    public void CommentsRule_Fix_DisabledOrSyntaxError_LeavesTheTextUnchanged(string text)
    {
        // Arrange: a region where the rule is disabled, or a syntax error

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "comments");

        // Assert: unchanged
        Assert.Equal(text, fixedFile.FixedText);
    }
}
