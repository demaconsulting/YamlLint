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

using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.Linting;
using DemaConsulting.YamlLint.Verify.Checks;
using DemaConsulting.YamlLint.Verify.Python;
using DemaConsulting.YamlLint.Verify.Verification;

namespace DemaConsulting.YamlLint.Verify.Tests.Checks;

/// <summary>
///     Unit tests for <see cref="LintDiffChecker"/>.
/// </summary>
public class LintDiffCheckerTests
{
    /// <summary>
    ///     The rules that the library checks in these tests.
    /// </summary>
    private static readonly HashSet<string> Implemented = ["colons", "commas", "line-length"];

    /// <summary>
    ///     Creates a problem of the library.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="column">The column.</param>
    /// <param name="rule">The rule.</param>
    /// <param name="level">The level.</param>
    /// <param name="message">The message.</param>
    /// <returns>The problem.</returns>
    private static LintProblem Ours(int line, int column, string rule, RuleLevel level = RuleLevel.Error, string message = "m") =>
        new("f.yaml", line, column, level, rule, message);

    /// <summary>
    ///     Creates a problem of yamllint.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="column">The column.</param>
    /// <param name="rule">The rule.</param>
    /// <param name="level">The level.</param>
    /// <param name="message">The message.</param>
    /// <returns>The problem.</returns>
    private static TheirProblem Theirs(int line, int column, string rule, string level = "error", string message = "m") =>
        new("f.yaml", line, column, level, message, rule);

    /// <summary>
    ///     Validates that identical problems match and produce no findings.
    /// </summary>
    [Fact]
    public void LintDiffChecker_Compare_SameProblems_MatchWithoutFindings()
    {
        // Arrange: both sides report the same two problems
        var ours = new[] { Ours(1, 5, "colons"), Ours(2, 1, "commas") };
        var theirs = new[] { Theirs(1, 5, "colons"), Theirs(2, 1, "commas") };

        // Act: compare
        var result = LintDiffChecker.Compare("f.yaml", "default", ours, theirs, Implemented);

        // Assert: two matches, no findings, a normal file
        Assert.Empty(result.Findings);
        Assert.Equal(1, result.Matches["colons"]);
        Assert.Equal(1, result.Matches["commas"]);
        Assert.Equal(PairBucket.Normal, result.Bucket);
    }

    /// <summary>
    ///     Validates that a problem that only the library reports is an ours-only failure with its position.
    /// </summary>
    [Fact]
    public void LintDiffChecker_Compare_ProblemOnlyInOurs_IsOursOnly()
    {
        // Arrange: the library reports a problem that yamllint does not
        var ours = new[] { Ours(3, 7, "colons") };

        // Act: compare
        var result = LintDiffChecker.Compare("f.yaml", "default", ours, [], Implemented);

        // Assert: one ours-only failure at that position
        var finding = Assert.Single(result.Findings);
        Assert.Equal(FindingKind.OursOnly, finding.Kind);
        Assert.Equal((3, 7, "colons"), (finding.Line, finding.Column, finding.Rule));
        Assert.True(finding.IsUnexpected);
        Assert.True(result.Failed);
    }

    /// <summary>
    ///     Validates that a problem that only yamllint reports, for a rule the library checks, is a theirs-only failure.
    /// </summary>
    [Fact]
    public void LintDiffChecker_Compare_ProblemOnlyInTheirs_IsTheirsOnly()
    {
        // Arrange: yamllint reports a problem of an implemented rule
        var theirs = new[] { Theirs(4, 2, "line-length") };

        // Act: compare
        var result = LintDiffChecker.Compare("f.yaml", "default", [], theirs, Implemented);

        // Assert: one theirs-only failure
        var finding = Assert.Single(result.Findings);
        Assert.Equal(FindingKind.TheirsOnly, finding.Kind);
        Assert.Equal("line-length", finding.Rule);
    }

    /// <summary>
    ///     Validates that problems of rules the library does not check are counted but never compared.
    /// </summary>
    [Fact]
    public void LintDiffChecker_Compare_RuleNotImplemented_IsCountedNotCompared()
    {
        // Arrange: yamllint reports two problems of a rule the library does not check
        var theirs = new[] { Theirs(1, 1, "indentation"), Theirs(2, 1, "indentation"), Theirs(3, 1, "truthy") };

        // Act: compare
        var result = LintDiffChecker.Compare("f.yaml", "default", [], theirs, Implemented);

        // Assert: no findings, the counts per rule
        Assert.Empty(result.Findings);
        Assert.Equal(2, result.NotImplemented["indentation"]);
        Assert.Equal(1, result.NotImplemented["truthy"]);
    }

    /// <summary>
    ///     Validates that the level is part of what makes two problems the same.
    /// </summary>
    [Fact]
    public void LintDiffChecker_Compare_SamePositionDifferentLevel_IsOneOursOnlyAndOneTheirsOnly()
    {
        // Arrange: the same place and rule but another level
        var ours = new[] { Ours(1, 1, "commas", RuleLevel.Warning) };
        var theirs = new[] { Theirs(1, 1, "commas", "error") };

        // Act: compare
        var result = LintDiffChecker.Compare("f.yaml", "default", ours, theirs, Implemented);

        // Assert: both differences are reported
        Assert.Contains(result.Findings, static f => f.Kind == FindingKind.OursOnly);
        Assert.Contains(result.Findings, static f => f.Kind == FindingKind.TheirsOnly);
    }

    /// <summary>
    ///     Validates that duplicates are compared as a multiset.
    /// </summary>
    [Fact]
    public void LintDiffChecker_Compare_DuplicateProblem_IsComparedAsMultiset()
    {
        // Arrange: the library reports the same problem twice, yamllint once
        var ours = new[] { Ours(1, 1, "commas"), Ours(1, 1, "commas") };
        var theirs = new[] { Theirs(1, 1, "commas") };

        // Act: compare
        var result = LintDiffChecker.Compare("f.yaml", "default", ours, theirs, Implemented);

        // Assert: one match and one ours-only
        Assert.Equal(1, result.Matches["commas"]);
        Assert.Equal(FindingKind.OursOnly, Assert.Single(result.Findings).Kind);
    }

    /// <summary>
    ///     Validates that a different message for the same problem is only informational.
    /// </summary>
    [Fact]
    public void LintDiffChecker_Compare_SameProblemDifferentMessage_IsInformational()
    {
        // Arrange: the same problem with other wording
        var ours = new[] { Ours(1, 1, "commas", message: "ours wording") };
        var theirs = new[] { Theirs(1, 1, "commas", message: "their wording") };

        // Act: compare
        var result = LintDiffChecker.Compare("f.yaml", "default", ours, theirs, Implemented);

        // Assert: a match, and an informational finding that does not fail
        Assert.Equal(1, result.Matches["commas"]);
        var finding = Assert.Single(result.Findings);
        Assert.Equal(FindingKind.MessageDiffers, finding.Kind);
        Assert.False(finding.IsUnexpected);
        Assert.False(result.Failed);
    }

    /// <summary>
    ///     Validates that a file both call invalid is bucketed separately and its differences do not fail.
    /// </summary>
    [Fact]
    public void LintDiffChecker_Compare_BothSyntaxErrors_IsSyntaxBucketWithInformationalDifferences()
    {
        // Arrange: both call the file invalid, and the other problems differ
        var ours = new[] { Ours(2, 1, "syntax", message: "ours"), Ours(1, 1, "commas") };
        var theirs = new[] { Theirs(2, 1, "syntax", message: "theirs") };

        // Act: compare
        var result = LintDiffChecker.Compare("f.yaml", "default", ours, theirs, Implemented);

        // Assert: the syntax bucket, the difference is informational, nothing fails
        Assert.Equal(PairBucket.SyntaxError, result.Bucket);
        Assert.Contains(result.Findings, static f => f.Kind == FindingKind.SyntaxFileDifference);
        Assert.False(result.Failed);
    }

    /// <summary>
    ///     Validates that a different place of the syntax error is informational.
    /// </summary>
    [Fact]
    public void LintDiffChecker_Compare_SyntaxErrorOnOtherLine_IsInformational()
    {
        // Arrange: both call the file invalid at different lines
        var ours = new[] { Ours(2, 1, "syntax") };
        var theirs = new[] { Theirs(5, 3, "syntax") };

        // Act: compare
        var result = LintDiffChecker.Compare("f.yaml", "default", ours, theirs, Implemented);

        // Assert: informational, not a failure
        Assert.Equal(FindingKind.SyntaxPositionDiffers, Assert.Single(result.Findings).Kind);
        Assert.False(result.Failed);
    }

    /// <summary>
    ///     Validates that the differences recorded for a file that both call invalid are limited.
    /// </summary>
    [Fact]
    public void LintDiffChecker_Compare_ManyDifferencesInSyntaxFile_AreLimited()
    {
        // Arrange: a file that both call invalid with fifty extra problems of the library
        var ours = Enumerable.Range(1, 50).Select(static line => Ours(line, 1, "commas")).Append(Ours(1, 1, "syntax")).ToList();
        var theirs = new[] { Theirs(1, 1, "syntax") };

        // Act: compare
        var result = LintDiffChecker.Compare("f.yaml", "default", ours, theirs, Implemented);

        // Assert: at most twenty are kept
        Assert.Equal(20, result.Findings.Count(static f => f.Kind == FindingKind.SyntaxFileDifference));
    }

    /// <summary>
    ///     Validates that a file that only the library calls invalid is a syntax mismatch failure.
    /// </summary>
    [Fact]
    public void LintDiffChecker_Compare_OnlyOursSyntax_IsSyntaxMismatch()
    {
        // Arrange: only the library reports a syntax problem
        var ours = new[] { Ours(3, 4, "syntax", message: "bad") };

        // Act: compare
        var result = LintDiffChecker.Compare("f.yaml", "default", ours, [], Implemented);

        // Assert: a failure that says who calls the file invalid
        var finding = Assert.Single(result.Findings);
        Assert.Equal(FindingKind.SyntaxMismatch, finding.Kind);
        Assert.Contains("only the library", finding.Detail, StringComparison.Ordinal);
        Assert.Equal((3, 4), (finding.Line, finding.Column));
        Assert.Equal(PairBucket.Normal, result.Bucket);
    }

    /// <summary>
    ///     Validates that a file that only yamllint calls invalid is a syntax mismatch failure.
    /// </summary>
    [Fact]
    public void LintDiffChecker_Compare_OnlyTheirsSyntax_IsSyntaxMismatch()
    {
        // Arrange: only yamllint reports a syntax problem
        var theirs = new[] { Theirs(1, 7, "syntax", message: "found character that cannot start any token") };

        // Act: compare
        var result = LintDiffChecker.Compare("f.yaml", "default", [], theirs, Implemented);

        // Assert: a failure that says yamllint calls the file invalid
        var finding = Assert.Single(result.Findings);
        Assert.Equal(FindingKind.SyntaxMismatch, finding.Kind);
        Assert.Contains("only yamllint", finding.Detail, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the other differences of a file that only one side calls invalid are informational.
    /// </summary>
    [Fact]
    public void LintDiffChecker_Compare_SyntaxMismatchFile_OtherDifferencesAreInformational()
    {
        // Arrange: only yamllint stops at a syntax error, and the sides differ on a rule problem after the start
        var ours = new[] { Ours(2, 3, "colons") };
        var theirs = new[] { Theirs(4, 1, "syntax", message: "bad"), Theirs(3, 1, "commas") };

        // Act: compare
        var result = LintDiffChecker.Compare("f.yaml", "default", ours, theirs, Implemented);

        // Assert: the syntax mismatch is the only failure; the two rule differences are informational
        var failure = Assert.Single(result.Findings, static f => f.Kind.IsFailure());
        Assert.Equal(FindingKind.SyntaxMismatch, failure.Kind);
        Assert.Equal(2, result.Findings.Count(static f => f.Kind == FindingKind.SyntaxFileDifference));
        Assert.Equal(PairBucket.Normal, result.Bucket);
    }

    /// <summary>
    ///     Validates that a file without problems on either side has no findings.
    /// </summary>
    [Fact]
    public void LintDiffChecker_Compare_NoProblems_IsClean()
    {
        // Arrange and act: nothing on either side
        var result = LintDiffChecker.Compare("f.yaml", "default", [], [], Implemented);

        // Assert: nothing
        Assert.Empty(result.Findings);
        Assert.Empty(result.Matches);
        Assert.False(result.Failed);
    }
}
