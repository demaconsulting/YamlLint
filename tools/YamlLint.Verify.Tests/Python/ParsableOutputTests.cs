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

using DemaConsulting.YamlLint.Verify.Python;

namespace DemaConsulting.YamlLint.Verify.Tests.Python;

/// <summary>
///     Unit tests for <see cref="ParsableOutput"/>.
/// </summary>
public class ParsableOutputTests
{
    /// <summary>
    ///     Validates that a normal problem line is read into its parts.
    /// </summary>
    [Fact]
    public void ParsableOutput_Parse_ProblemLine_ReadsEveryField()
    {
        // Arrange: one line as yamllint prints it
        const string output = "a/b.yaml:3:14: [warning] missing document start \"---\" (document-start)\n";

        // Act: parse it
        var problems = ParsableOutput.Parse(output, out var stray);

        // Assert: the fields are read and nothing is left over
        var problem = Assert.Single(problems);
        Assert.Equal(new TheirProblem("a/b.yaml", 3, 14, "warning", "missing document start \"---\"", "document-start"), problem);
        Assert.Empty(stray);
    }

    /// <summary>
    ///     Validates that a Windows path with a drive letter is read as the path.
    /// </summary>
    [Fact]
    public void ParsableOutput_Parse_WindowsPath_KeepsTheDriveColon()
    {
        // Arrange: a path with a drive letter and backslashes
        const string output = "C:\\work\\x.yaml:1:2: [error] syntax error: boom (syntax)\r\n";

        // Act: parse it
        var problems = ParsableOutput.Parse(output, out _);

        // Assert: the path is whole and the CR is gone
        var problem = Assert.Single(problems);
        Assert.Equal("C:\\work\\x.yaml", problem.Path);
        Assert.Equal("syntax", problem.Rule);
        Assert.Equal("syntax error: boom", problem.Message);
    }

    /// <summary>
    ///     Validates that parentheses inside the message do not become the rule.
    /// </summary>
    [Fact]
    public void ParsableOutput_Parse_ParenthesesInMessage_OnlyTheLastGroupIsTheRule()
    {
        // Arrange: a message with its own parenthesized text
        const string output = "f.yaml:2:1: [error] too many spaces (expected 1, found 3) (colons)\n";

        // Act: parse it
        var problem = Assert.Single(ParsableOutput.Parse(output, out _));

        // Assert: the rule is the last group
        Assert.Equal("colons", problem.Rule);
        Assert.Equal("too many spaces (expected 1, found 3)", problem.Message);
    }

    /// <summary>
    ///     Validates that a problem without a rule has an empty rule.
    /// </summary>
    [Fact]
    public void ParsableOutput_Parse_NoRule_HasEmptyRule()
    {
        // Arrange: a line without a trailing rule
        const string output = "f.yaml:1:1: [error] something odd\n";

        // Act: parse it
        var problem = Assert.Single(ParsableOutput.Parse(output, out _));

        // Assert: the rule is empty and the message whole
        Assert.Equal(string.Empty, problem.Rule);
        Assert.Equal("something odd", problem.Message);
    }

    /// <summary>
    ///     Validates that a line that is not a problem continues the message of the previous problem.
    /// </summary>
    [Fact]
    public void ParsableOutput_Parse_ContinuationLine_ExtendsThePreviousMessage()
    {
        // Arrange: a problem whose message continues on the next line
        const string output = "f.yaml:1:1: [error] first part\n  second part (syntax)\n";

        // Act: parse it
        var problem = Assert.Single(ParsableOutput.Parse(output, out var stray));

        // Assert: the message is joined, and the rule that ends the last line is the rule of the problem
        Assert.Equal("first part second part", problem.Message);
        Assert.Equal("syntax", problem.Rule);
        Assert.Empty(stray);
    }

    /// <summary>
    ///     Validates that a continuation line without a rule keeps the problem without a rule.
    /// </summary>
    [Fact]
    public void ParsableOutput_Parse_ContinuationLineWithoutRule_HasNoRule()
    {
        // Arrange: a problem without a rule whose message continues on the next line
        const string output = "f.yaml:1:1: [error] first part\n  second part (a, b)\n";

        // Act: parse it
        var problem = Assert.Single(ParsableOutput.Parse(output, out var stray));

        // Assert: the message is joined, and parentheses that are not a rule id stay in the message
        Assert.Equal("first part second part (a, b)", problem.Message);
        Assert.Equal(string.Empty, problem.Rule);
        Assert.Empty(stray);
    }

    /// <summary>
    ///     Validates that a line before any problem that is not a problem is returned as unrecognized.
    /// </summary>
    [Fact]
    public void ParsableOutput_Parse_StrayLineFirst_IsReported()
    {
        // Arrange: output that starts with a line that is not a problem
        const string output = "unexpected banner\nf.yaml:1:1: [error] x (syntax)\n";

        // Act: parse it
        var problems = ParsableOutput.Parse(output, out var stray);

        // Assert: the banner is stray and the problem is read
        Assert.Equal(["unexpected banner"], stray);
        Assert.Single(problems);
    }

    /// <summary>
    ///     Validates that empty output has no problems.
    /// </summary>
    [Fact]
    public void ParsableOutput_Parse_EmptyOutput_HasNoProblems()
    {
        // Arrange and act: parse nothing
        var problems = ParsableOutput.Parse(string.Empty, out var stray);

        // Assert: nothing at all
        Assert.Empty(problems);
        Assert.Empty(stray);
    }
}
