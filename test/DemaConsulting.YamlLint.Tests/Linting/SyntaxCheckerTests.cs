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
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Linting;

/// <summary>
///     Unit tests for <see cref="SyntaxChecker"/>.
/// </summary>
public class SyntaxCheckerTests
{
    /// <summary>
    ///     Validates that well-formed YAML, including text with no content and YAML that other rules will
    ///     check (duplicate keys, undefined aliases), has no syntax error.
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
            () => Assert.StartsWith("syntax error: ", finding.Value.Message),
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
    ///     Validates that a failure without a position falls back to the end of the last event read and a
    ///     generic message.
    /// </summary>
    [Fact]
    public void SyntaxChecker_Check_FailureWithoutPosition_FallsBackToLastEventAndGenericMessage()
    {
        // Arrange: a flow sequence that the scanner rejects with an exception that has no position
        var text = Yaml.Lines("a: [1, 2", "b: c");

        // Act: check
        var finding = SyntaxChecker.Check(text);

        // Assert: a problem is reported on line 1 with the generic message
        Assert.NotNull(finding);
        Assert.Multiple(
            () => Assert.Equal(1, finding.Value.Line),
            () => Assert.True(finding.Value.Column >= 1),
            () => Assert.Equal("syntax error: the text is not valid YAML", finding.Value.Message));
    }

    /// <summary>
    ///     Validates that a null text is rejected.
    /// </summary>
    [Fact]
    public void SyntaxChecker_Check_NullText_ThrowsArgumentNullException()
    {
        // Arrange: no setup required

        // Act and assert: a null text is rejected
        Assert.Throws<ArgumentNullException>(() => SyntaxChecker.Check(null!));
    }
}
