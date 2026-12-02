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
    ///     (duplicate keys, undefined aliases), and a tab that separates an indicator from a scalar, a flow collection,
    ///     or a comment, has no syntax error.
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
    [InlineData("a:\tb\n")]
    [InlineData("-\tb\n")]
    [InlineData("-\t-1\n")]
    [InlineData("-\t[a, b]\n")]
    [InlineData("-\t{a: b}\n")]
    [InlineData("-\t# comment\n  - a\n")]
    [InlineData("?\ta\n:\tb\n")]
    [InlineData("a:\t\n  b: c\n")]
    [InlineData("- a\t\n- b\n")]
    [InlineData("a: b\t# c\n")]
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
    ///     Validates that a tab between a block indicator and a block collection that starts on the same line is a
    ///     syntax error at the tab.
    /// </summary>
    [Theory]
    [InlineData("-\t-\n", 1, 2)]
    [InlineData("- \t-\n", 1, 3)]
    [InlineData("?\t-\n", 1, 2)]
    [InlineData("?\tkey: a\n", 1, 2)]
    [InlineData("? key:\n:\tkey: a\n", 2, 2)]
    [InlineData("-\tkey: v\n", 1, 2)]
    [InlineData("a:\n  -\t- b\n", 2, 4)]
    public void SyntaxChecker_Check_TabBeforeBlockCollection_ReportsTheTab(string text, int line, int column)
    {
        // Arrange: the text under test

        // Act: check
        var finding = SyntaxChecker.Check(text);

        // Assert: a syntax error at the tab
        Assert.Equal(new RuleFinding(line, column, "syntax error: found a tab character where an indentation space is expected"), finding);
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
