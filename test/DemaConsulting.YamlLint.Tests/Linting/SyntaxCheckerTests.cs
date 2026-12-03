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

using DemaConsulting.YamlLint.Linting;
using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Linting;

/// <summary>
///     Unit tests for <see cref="SyntaxChecker"/>.
/// </summary>
public class SyntaxCheckerTests
{
    /// <summary>
    ///     Validates that well-formed YAML, including text with no content, YAML that other rules will check
    ///     (duplicate keys, undefined aliases), and a tab inside a quoted scalar, a block scalar, or a comment, has
    ///     no syntax error.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("# only a comment\n")]
    [InlineData("a: 1\nb:\n  - x\n  - y\n")]
    [InlineData("---\na: 1\n---\nb: 2\n...\n")]
    [InlineData("a: [1, 2]\nb: {c: d}\n")]
    [InlineData("a: |\n  literal # not a comment\n  text\n")]
    [InlineData("a: 1\na: 2\n")]
    [InlineData("a: *undefined\n")]
    [InlineData("a: \"x\ty\"\n")]
    [InlineData("a: 'x\ty'\n")]
    [InlineData("a: |\n  x\ty\n")]
    [InlineData("# a\tb\n")]
    [InlineData("a: b # c\td\n")]
    [InlineData("a\n...\n---\nb\n")]
    [InlineData("? a\n: b\n")]
    [InlineData("{a: b, c}\n")]
    public void SyntaxChecker_Check_WellFormedYaml_ReturnsNull(string text)
    {
        // Arrange: well-formed text from the test case

        // Act: check
        var finding = SyntaxChecker.Check(text);

        // Assert: no syntax error
        Assert.Null(finding);
    }

    /// <summary>
    ///     Validates the position and the message of a syntax error caused by bad indentation.
    /// </summary>
    [Fact]
    public void SyntaxChecker_Check_BadIndentation_ReportsPositionAndMessage()
    {
        // Arrange: a mapping whose third line is indented by one space
        var text = Yaml.Lines("a:", "  b: 1", " c: 2");

        // Act: check
        var finding = SyntaxChecker.Check(text);

        // Assert: the error is reported at the pinned position with the parser's reason and no position prefix
        Assert.NotNull(finding);
        Assert.Multiple(
            () => Assert.Equal(3, finding.Value.Line),
            () => Assert.Equal(2, finding.Value.Column),
            () => Assert.Equal(
                "syntax error: while parsing a block mapping, did not find expected key",
                finding.Value.Message));
    }

    /// <summary>
    ///     Validates that a continuation line of a double-quoted scalar that is not indented more than its key (the
    ///     text of issue 16 and the yaml-test-suite case QB6E) is reported at that line with an actionable message.
    /// </summary>
    [Theory]
    [InlineData("key:\n  child: \"first line\n  continued at the parent's indentation\"\n", 3, 3)]
    [InlineData("---\nquoted: \"a\nb\nc\"\n", 3, 1)]
    [InlineData("key:\n  child: \"first\n    fine\n  bad\"\n", 4, 3)]
    [InlineData("- a: \"x\n  y\"\n", 2, 3)]
    public void SyntaxChecker_Check_QuotedScalarNotIndentedBehindKey_ReportsActionableMessage(string text, int line, int column)
    {
        // Arrange: the text under test

        // Act: check
        var finding = SyntaxChecker.Check(text);

        // Assert: the error is at the first continuation line that is not indented enough, and says what to change
        Assert.Equal(
            new RuleFinding(line, column, "syntax error: continuation line of a quoted scalar must be indented more than its key"),
            finding);
    }

    /// <summary>
    ///     Validates that a multi-line double-quoted scalar whose continuation lines are indented more than its key is
    ///     well-formed.
    /// </summary>
    [Fact]
    public void SyntaxChecker_Check_QuotedScalarIndentedBehindKey_ReturnsNull()
    {
        // Arrange: the text of issue 16 with the continuation line indented one level deeper than the key
        var text = Yaml.Lines("key:", "  child: \"first line", "    continued deeper\"");

        // Act: check
        var finding = SyntaxChecker.Check(text);

        // Assert: no syntax error
        Assert.Null(finding);
    }

    /// <summary>
    ///     Validates that the reason of an unquoted scalar error is the parser's, in the style of yamllint.
    /// </summary>
    [Fact]
    public void SyntaxChecker_Check_UnclosedQuote_ReportsParserReasonInLowerCaseWithoutPeriod()
    {
        // Arrange: a double-quoted scalar that is never closed
        var text = Yaml.Lines("a: \"abc");

        // Act: check
        var finding = SyntaxChecker.Check(text);

        // Assert: the reason of the parser is kept, lower-cased, without a final period or position text
        Assert.NotNull(finding);
        Assert.Multiple(
            () => Assert.Equal(1, finding.Value.Line),
            () => Assert.Equal(
                "syntax error: while scanning a quoted scalar, found unexpected end of stream",
                finding.Value.Message),
            () => Assert.DoesNotContain("Idx:", finding.Value.Message),
            () => Assert.DoesNotContain('\n', finding.Value.Message));
    }

    /// <summary>
    ///     Validates the position of a syntax error in an unclosed flow collection.
    /// </summary>
    [Fact]
    public void SyntaxChecker_Check_UnclosedFlowSequence_ReportsPosition()
    {
        // Arrange: a flow sequence that is never closed
        var text = Yaml.Lines("a: [1,");

        // Act: check
        var finding = SyntaxChecker.Check(text);

        // Assert: the error is reported where the text ends
        Assert.NotNull(finding);
        Assert.Multiple(
            () => Assert.Equal(2, finding.Value.Line),
            () => Assert.Equal(1, finding.Value.Column),
            () => Assert.StartsWith("syntax error: ", finding.Value.Message));
    }

    /// <summary>
    ///     Validates that a tab used for indentation is a syntax error with a position on the offending line.
    /// </summary>
    [Fact]
    public void SyntaxChecker_Check_TabIndentation_ReportsErrorOnTheLine()
    {
        // Arrange: a mapping whose second line is indented with a tab
        var text = Yaml.Lines("a: 1", "\tb: 2");

        // Act: check
        var finding = SyntaxChecker.Check(text);

        // Assert: an error is reported on the first line (the position of this error is coarse)
        Assert.NotNull(finding);
        Assert.Multiple(
            () => Assert.InRange(finding.Value.Line, 1, 2),
            () => Assert.True(finding.Value.Column >= 1),
            () => Assert.StartsWith("syntax error: ", finding.Value.Message));
    }

    /// <summary>
    ///     Validates that a tab after a flow sequence, and a bare document after a document end marker, which the YAML
    ///     reader accepts and yamllint reports as syntax errors, are reported with the position and the reason that
    ///     yamllint gives (the two cases of the bug report). A tab after a document end marker is judged as PyYAML
    ///     does: the parser meets a key that is complete before the tab first, but the scanner meets the tab first
    ///     when it holds back a possible key.
    /// </summary>
    [Theory]
    [InlineData("[ots]\t\n", 1, 6, "syntax error: found character '\\t' that cannot start any token")]
    [InlineData("a: [ots]\t\n", 1, 9, "syntax error: found character '\\t' that cannot start any token")]
    [InlineData("a: 1\n...\nb\t: 2\n", 3, 2, "syntax error: found character '\\t' that cannot start any token")]
    [InlineData("a\n...\nb\t\n", 3, 2, "syntax error: found character '\\t' that cannot start any token")]
    [InlineData("a: 1\n...\nb:\t2\n", 3, 1, "syntax error: expected '<document start>', but found '<block mapping start>'")]
    [InlineData("a: 1\n...\nb: [x\t]\n", 3, 1, "syntax error: expected '<document start>', but found '<block mapping start>'")]
    [InlineData("---\nscalar\n...\nkey: value\n", 4, 1, "syntax error: expected '<document start>', but found '<block mapping start>'")]
    [InlineData("a: 1\n...\nb: 2\n", 3, 1, "syntax error: expected '<document start>', but found '<block mapping start>'")]
    [InlineData("a\n...\nb\n", 3, 1, "syntax error: expected '<document start>', but found '<scalar>'")]
    public void SyntaxChecker_Check_BugReportCases_ReportsTheSyntaxErrorOfYamllint(string text, int line, int column, string message)
    {
        // Arrange: the text under test

        // Act: check
        var finding = SyntaxChecker.Check(text);

        // Assert: the position and the message are those of yamllint
        Assert.Equal(new RuleFinding(line, column, message), finding);
    }

    /// <summary>
    ///     Validates that a tab where a token must start, a colon without a key, a document marker out of place, and the
    ///     other text that yamllint rejects and the YAML reader accepts are reported as syntax errors, and that the
    ///     first of two such places is the one that is reported.
    /// </summary>
    [Theory]
    [InlineData("a:\tb\n", 1, 3)]
    [InlineData("-\t-1\n", 1, 2)]
    [InlineData("-\tkey: v\n", 1, 2)]
    [InlineData("a:\n  -\t- b\n", 2, 4)]
    [InlineData("? key:\n:\tkey: a\n", 2, 2)]
    [InlineData(": a\n", 1, 1)]
    [InlineData("a: b\n: c\n", 2, 1)]
    [InlineData("{\"a\"\n: b}\n", 2, 1)]
    [InlineData("[a: b, :c]\n", 1, 8)]
    [InlineData("...\n", 1, 1)]
    [InlineData("- &a.b x\n", 1, 5)]
    [InlineData("%YAML 1.1#x\n---\n", 1, 10)]
    [InlineData("a: %b\na:\tc\n", 1, 4)]
    [InlineData("a:\tb\n: c\n", 1, 3)]
    public void SyntaxChecker_Check_TextThatPyYamlRejects_ReportsTheFirstFailure(string text, int line, int column)
    {
        // Arrange: the text under test

        // Act: check
        var finding = SyntaxChecker.Check(text);

        // Assert: a syntax error at the position of the first failure
        Assert.NotNull(finding);
        Assert.Multiple(
            () => Assert.Equal((line, column), (finding.Value.Line, finding.Value.Column)),
            () => Assert.StartsWith("syntax error: ", finding.Value.Message));
    }

    /// <summary>
    ///     Validates that a scanner failure of yamllint that comes before a parser failure is the one reported, and
    ///     the other way round.
    /// </summary>
    [Fact]
    public void SyntaxChecker_Check_ScannerAndParserFailure_ReportsTheEarlierOne()
    {
        // Arrange: a colon without a key on line 1, and a tab on line 2; and the same two the other way round
        var parserFirst = SyntaxChecker.Check(": a\nb:\tc\n");
        var scannerFirst = SyntaxChecker.Check("b:\tc\n: a\n");

        // Assert: the first failure of each text is reported
        Assert.Multiple(
            () => Assert.Equal(new RuleFinding(1, 1, "syntax error: expected <block end>, but found ':'"), parserFirst),
            () => Assert.Equal(
                new RuleFinding(1, 3, "syntax error: found character '\\t' that cannot start any token"),
                scannerFirst));
    }

    /// <summary>
    ///     Validates that a failure without a position or reason falls back to the end of the last event read
    ///     and names the flow collection that was left open.
    /// </summary>
    [Fact]
    public void SyntaxChecker_Check_FailureWithoutPosition_FallsBackToLastEventAndNamesOpenFlowCollection()
    {
        // Arrange: a flow sequence that the scanner rejects with an exception that has no position or reason
        var text = Yaml.Lines("a: [1, 2", "b: c");

        // Act: check
        var finding = SyntaxChecker.Check(text);

        // Assert: a problem is reported on line 1 and the reason says where the open collection started
        Assert.NotNull(finding);
        Assert.Multiple(
            () => Assert.Equal(1, finding.Value.Line),
            () => Assert.True(finding.Value.Column >= 1),
            () => Assert.StartsWith(
                "syntax error: could not find the end of the flow collection that starts at line 1, column 4",
                finding.Value.Message));
    }

    /// <summary>
    ///     Validates that a tag that the scanner rejects with an argument exception is reported as a syntax error and does
    ///     not stop the checker.
    /// </summary>
    [Fact]
    public void SyntaxChecker_Check_TagRejectedByScanner_ReportsSyntaxProblem()
    {
        // Arrange: a tag whose handle is not a valid URI
        var text = Yaml.Lines("!!str] a: 1");

        // Act: check
        var finding = SyntaxChecker.Check(text);

        // Assert: a syntax error is reported on line 1, and nothing is thrown
        Assert.NotNull(finding);
        Assert.Multiple(
            () => Assert.Equal(1, finding.Value.Line),
            () => Assert.StartsWith("syntax error: ", finding.Value.Message));
    }

    /// <summary>
    ///     Validates that a null text is rejected.
    /// </summary>
    [Fact]
    public void SyntaxChecker_Check_NullText_ThrowsArgumentNullException()
    {
        // Arrange: no setup required

        // Act and assert: a null text and a null document are rejected
        Assert.Throws<ArgumentNullException>(() => SyntaxChecker.Check((string)null!));
        Assert.Throws<ArgumentNullException>(() => SyntaxChecker.Check((SourceDocument)null!));
    }
}
