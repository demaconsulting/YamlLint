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
using DemaConsulting.YamlLint.Verify.FixCheck;
using DemaConsulting.YamlLint.Verify.Python;
using DemaConsulting.YamlLint.Verify.Verification;

namespace DemaConsulting.YamlLint.Verify.Tests.FixCheck;

/// <summary>
///     Unit tests for <see cref="FixChecker"/>: each property of a correct fix is broken on purpose by a fake fixer.
/// </summary>
public class FixCheckerTests
{
    /// <summary>
    ///     A text with a trailing space, which the default configuration reports as a problem.
    /// </summary>
    private const string Dirty = "---\n# note about a\na: 1 \n";

    /// <summary>
    ///     Creates a configuration choice of the default preset.
    /// </summary>
    private static ConfigChoice Default { get; } = new(ConfigChoice.DefaultName, YamlLintSettings.Default, ["-d", "default"]);

    /// <summary>
    ///     Runs the checker.
    /// </summary>
    /// <param name="text">The original text.</param>
    /// <param name="fixer">The fixer.</param>
    /// <param name="py">The PyYAML fake.</param>
    /// <returns>The result.</returns>
    private static Task<PairResult> CheckAsync(string text, FakeFixer fixer, FakePyYamlLoader? py = null) =>
        new FixChecker(fixer, py ?? new FakePyYamlLoader(), TimeSpan.FromSeconds(30)).CheckAsync("f.yaml", text, Default);

    /// <summary>
    ///     Validates that a problem of a rule that has no fix is expected to remain: it is informational, not a failure.
    /// </summary>
    [Fact]
    public async Task FixChecker_CheckAsync_ReportOnlyRuleProblem_IsNotFixedByDesign()
    {
        // Arrange: a repeated key, which no fixer resolves
        const string text = "---\na: 1\nb: 2\na: 3\n";
        var fixer = new FakeFixer();

        // Act: check
        var result = await CheckAsync(text, fixer);

        // Assert: the problem is informational, with its rule, and the run has no failure
        var finding = Assert.Single(result.Findings);
        Assert.Multiple(
            () => Assert.Equal(FindingKind.NotFixedByDesign, finding.Kind),
            () => Assert.Equal("key-duplicates", finding.Rule),
            () => Assert.False(finding.Kind.IsFailure()),
            () => Assert.False(result.Failed));
    }

    /// <summary>
    ///     Validates that a problem of an unsafe rule is expected while the unsafe fixes are off, and is a failure
    ///     when they are on.
    /// </summary>
    /// <param name="unsafeFixes">Whether the fixer runs the unsafe fixes.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FixChecker_CheckAsync_UnsafeRuleProblem_IsExpectedOnlyWithoutUnsafeFixes(bool unsafeFixes)
    {
        // Arrange: a truthy word that the fake fixer leaves
        const string text = "---\na: yes\n";
        var fixer = new FakeFixer { UnsafeFixes = unsafeFixes };

        // Act: check
        var result = await CheckAsync(text, fixer);

        // Assert: informational without the unsafe fixes, a failure with them
        var finding = Assert.Single(result.Findings, static f => f.Rule == "truthy");
        Assert.Equal(unsafeFixes ? FindingKind.NotLintClean : FindingKind.NotFixedByDesign, finding.Kind);
    }

    /// <summary>
    ///     Validates that a safe fix is held to the data of YAML 1.2, and an unsafe run is not.
    /// </summary>
    /// <param name="unsafeFixes">Whether the fixer runs the unsafe fixes.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FixChecker_CheckAsync_ValueRewriteKeepingYamlOneOne_IsDataChangedOnlyForSafeFixes(bool unsafeFixes)
    {
        // Arrange: a fixer that writes yes as true, which is the same value for PyYAML but not under YAML 1.2
        var fixer = new FakeFixer
        {
            UnsafeFixes = unsafeFixes,
            Behavior = static text => new FixAttempt(text.Replace("yes", "true", StringComparison.Ordinal))
        };

        // Act: check
        var result = await CheckAsync("---\na: yes\n", fixer);

        // Assert: the safe run reports the YAML 1.2 change; the PyYAML check and the YAML 1.1 model never do
        var changes = result.Findings.Where(static f => f.Kind == FindingKind.DataChanged).ToList();
        Assert.Multiple(
            () => Assert.Equal(unsafeFixes ? 0 : 1, changes.Count),
            () => Assert.All(changes, static f => Assert.Contains("YAML 1.2", f.Detail, StringComparison.Ordinal)),
            () => Assert.DoesNotContain(result.Findings, static f => f.Kind == FindingKind.PyYamlDataChanged));
    }

    /// <summary>
    ///     Validates that a correct fix has no findings.
    /// </summary>
    [Fact]
    public async Task FixChecker_CheckAsync_CorrectFix_HasNoFindings()
    {
        // Arrange: a fixer that removes the trailing space and nothing else
        var fixer = new FakeFixer { Behavior = static text => new FixAttempt(text.Replace(" \n", "\n", StringComparison.Ordinal)) };

        // Act: check
        var result = await CheckAsync(Dirty, fixer);

        // Assert: nothing found, and the fixer ran twice (fix and stability)
        Assert.Empty(result.Findings);
        Assert.Equal(PairBucket.Normal, result.Bucket);
        Assert.Equal(2, fixer.Calls);
    }

    /// <summary>
    ///     Validates that an unchanged problem is reported as not lint clean with its position and rule.
    /// </summary>
    [Fact]
    public async Task FixChecker_CheckAsync_FixerLeavesProblem_ReportsNotLintClean()
    {
        // Arrange: a fixer that changes nothing
        var fixer = new FakeFixer();

        // Act: check
        var result = await CheckAsync(Dirty, fixer);

        // Assert: the trailing space is still there
        var finding = Assert.Single(result.Findings);
        Assert.Equal(FindingKind.NotLintClean, finding.Kind);
        Assert.Equal(("trailing-spaces", 3), (finding.Rule, finding.Line));
    }

    /// <summary>
    ///     Validates that a change of the data is reported by both data checks.
    /// </summary>
    [Fact]
    public async Task FixChecker_CheckAsync_DataChanged_IsReportedByBothChecks()
    {
        // Arrange: a fixer that changes the value 1 into 2 (and removes the space)
        var fixer = new FakeFixer { Behavior = static text => new FixAttempt(text.Replace("a: 1 ", "a: 2", StringComparison.Ordinal)) };

        // Act: check
        var result = await CheckAsync(Dirty, fixer);

        // Assert: the model and PyYAML both see the change
        Assert.Contains(result.Findings, static f => f.Kind == FindingKind.DataChanged);
        Assert.Contains(result.Findings, static f => f.Kind == FindingKind.PyYamlDataChanged);
    }

    /// <summary>
    ///     Validates that a fix that makes the text invalid is a data change.
    /// </summary>
    [Fact]
    public async Task FixChecker_CheckAsync_FixedTextInvalid_IsDataChanged()
    {
        // Arrange: a fixer that breaks the text
        var fixer = new FakeFixer { Behavior = static _ => new FixAttempt("a: [1\n") };

        // Act: check
        var result = await CheckAsync(Dirty, fixer);

        // Assert: reported as data changed with the reason
        var finding = Assert.Single(result.Findings, static f => f.Kind == FindingKind.DataChanged);
        Assert.Contains("no longer valid", finding.Detail, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a lost word of a comment is reported.
    /// </summary>
    [Fact]
    public async Task FixChecker_CheckAsync_CommentWordLost_IsReported()
    {
        // Arrange: a fixer that drops the comment
        var fixer = new FakeFixer { Behavior = static _ => new FixAttempt("---\na: 1\n") };

        // Act: check
        var result = await CheckAsync(Dirty, fixer);

        // Assert: the comment words are named
        var finding = Assert.Single(result.Findings, static f => f.Kind == FindingKind.CommentsChanged);
        Assert.Contains("about", finding.Detail, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that re-wrapped comments are not a change.
    /// </summary>
    [Fact]
    public async Task FixChecker_CheckAsync_CommentRewrapped_IsNotAChange()
    {
        // Arrange: a fixer that wraps the comment and fixes the space
        var fixer = new FakeFixer
        {
            Behavior = static text => new FixAttempt(text.Replace("# note about a\n", "# note\n# about a\n", StringComparison.Ordinal).Replace(" \n", "\n", StringComparison.Ordinal))
        };

        // Act: check
        var result = await CheckAsync(Dirty, fixer);

        // Assert: the idempotence check passes only if the fixer is stable; the comment is not reported
        Assert.DoesNotContain(result.Findings, static f => f.Kind == FindingKind.CommentsChanged);
    }

    /// <summary>
    ///     Validates that a fix that is not stable is reported with the first line that changes.
    /// </summary>
    [Fact]
    public async Task FixChecker_CheckAsync_SecondFixChangesText_IsNotIdempotent()
    {
        // Arrange: a fixer that appends a comment every time it runs, so the second run differs
        var fixer = new FakeFixer { Behavior = static text => new FixAttempt(text.Replace(" \n", "\n", StringComparison.Ordinal) + "# x\n") };

        // Act: check
        var result = await CheckAsync(Dirty, fixer);

        // Assert: not idempotent
        Assert.Contains(result.Findings, static f => f.Kind == FindingKind.NotIdempotent);
    }

    /// <summary>
    ///     Validates that a refusal of a valid file is a finding.
    /// </summary>
    [Fact]
    public async Task FixChecker_CheckAsync_Refusal_IsReported()
    {
        // Arrange: a fixer that refuses
        var fixer = new FakeFixer { Behavior = static text => new FixAttempt(text, "would change the data") };

        // Act: check
        var result = await CheckAsync(Dirty, fixer);

        // Assert: one refusal with the reason, and no other check ran
        var finding = Assert.Single(result.Findings);
        Assert.Equal(FindingKind.FixRefused, finding.Kind);
        Assert.Equal("would change the data", finding.Detail);
    }

    /// <summary>
    ///     Validates that an exception of the fixer is a crash and the pair is incomplete.
    /// </summary>
    [Fact]
    public async Task FixChecker_CheckAsync_FixerThrows_IsACrash()
    {
        // Arrange: a fixer that throws
        var fixer = new FakeFixer { Behavior = static _ => throw new InvalidOperationException("boom") };

        // Act: check
        var result = await CheckAsync(Dirty, fixer);

        // Assert: a crash finding with the exception, an incomplete pair
        var finding = Assert.Single(result.Findings);
        Assert.Equal(FindingKind.FixCrash, finding.Kind);
        Assert.Contains("boom", finding.Detail, StringComparison.Ordinal);
        Assert.Equal(PairBucket.Incomplete, result.Bucket);
    }

    /// <summary>
    ///     Validates that an exception of the second fix is a crash too.
    /// </summary>
    [Fact]
    public async Task FixChecker_CheckAsync_SecondFixThrows_IsACrash()
    {
        // Arrange: a fixer that works once and then throws
        var calls = 0;
        var fixer = new FakeFixer
        {
            Behavior = text => ++calls > 1 ? throw new InvalidOperationException("second") : new FixAttempt(text.Replace(" \n", "\n", StringComparison.Ordinal))
        };

        // Act: check
        var result = await CheckAsync(Dirty, fixer);

        // Assert: the crash of the second fix is reported
        Assert.Contains(result.Findings, static f => f.Kind == FindingKind.FixCrash && f.Detail.Contains("second", StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that invalid YAML is only checked for crashes: no other finding, even if the fixer changes it.
    /// </summary>
    [Fact]
    public async Task FixChecker_CheckAsync_InvalidYaml_OnlyChecksForCrashes()
    {
        // Arrange: invalid YAML and a fixer that changes it
        var fixer = new FakeFixer { Behavior = static _ => new FixAttempt("something else\n") };

        // Act: check
        var result = await CheckAsync("a: [1, 2\n", fixer);

        // Assert: no findings, in the syntax bucket
        Assert.Empty(result.Findings);
        Assert.Equal(PairBucket.SyntaxError, result.Bucket);
    }

    /// <summary>
    ///     Validates that a crash of the fixer on invalid YAML is still reported.
    /// </summary>
    [Fact]
    public async Task FixChecker_CheckAsync_FixerThrowsOnInvalidYaml_IsACrash()
    {
        // Arrange: a fixer that throws
        var fixer = new FakeFixer { Behavior = static _ => throw new InvalidOperationException("bad input") };

        // Act: check
        var result = await CheckAsync("a: [1, 2\n", fixer);

        // Assert: the crash is reported
        Assert.Equal(FindingKind.FixCrash, Assert.Single(result.Findings).Kind);
    }

    /// <summary>
    ///     Validates that a text PyYAML cannot load is skipped by the PyYAML check, as information only.
    /// </summary>
    [Fact]
    public async Task FixChecker_CheckAsync_OriginalNotLoadableByPyYaml_IsSkipped()
    {
        // Arrange: PyYAML cannot load anything, and the fixer fixes correctly
        var py = new FakePyYamlLoader { Load = static _ => new PyYamlLoad(false, null, "ConstructorError: cannot construct") };
        var fixer = new FakeFixer { Behavior = static text => new FixAttempt(text.Replace(" \n", "\n", StringComparison.Ordinal)) };

        // Act: check
        var result = await CheckAsync(Dirty, fixer, py);

        // Assert: only an informational finding
        var finding = Assert.Single(result.Findings);
        Assert.Equal(FindingKind.PyYamlSkipped, finding.Kind);
        Assert.False(result.Failed);
    }

    /// <summary>
    ///     Validates that a fixed text PyYAML can no longer load is a PyYAML data change.
    /// </summary>
    [Fact]
    public async Task FixChecker_CheckAsync_FixedTextNotLoadableByPyYaml_IsDataChanged()
    {
        // Arrange: PyYAML loads the original but not the fixed text
        var py = new FakePyYamlLoader { Load = static text => text.Contains(" \n", StringComparison.Ordinal) ? new PyYamlLoad(true, text, null) : new PyYamlLoad(false, null, "ScannerError") };
        var fixer = new FakeFixer { Behavior = static text => new FixAttempt(text.Replace(" \n", "\n", StringComparison.Ordinal)) };

        // Act: check
        var result = await CheckAsync(Dirty, fixer, py);

        // Assert: reported
        var finding = Assert.Single(result.Findings);
        Assert.Equal(FindingKind.PyYamlDataChanged, finding.Kind);
        Assert.Contains("ScannerError", finding.Detail, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a PyYAML that times out is a timeout finding and the other checks still run.
    /// </summary>
    [Fact]
    public async Task FixChecker_CheckAsync_PyYamlTimesOut_IsATimeout()
    {
        // Arrange: PyYAML times out
        var py = new FakePyYamlLoader { Throw = new TimeoutException("PyYAML exceeded the time limit.") };
        var fixer = new FakeFixer { Behavior = static text => new FixAttempt(text.Replace(" \n", "\n", StringComparison.Ordinal)) };

        // Act: check
        var result = await CheckAsync(Dirty, fixer, py);

        // Assert: a timeout, nothing else
        Assert.Equal(FindingKind.Timeout, Assert.Single(result.Findings).Kind);
    }

    /// <summary>
    ///     Validates that a PyYAML failure is reported as a Python failure.
    /// </summary>
    [Fact]
    public async Task FixChecker_CheckAsync_PyYamlFails_IsAPythonFailure()
    {
        // Arrange: PyYAML cannot be run
        var py = new FakePyYamlLoader { Throw = new InvalidOperationException("PyYAML failed (1)") };
        var fixer = new FakeFixer { Behavior = static text => new FixAttempt(text.Replace(" \n", "\n", StringComparison.Ordinal)) };

        // Act: check
        var result = await CheckAsync(Dirty, fixer, py);

        // Assert: reported as a failure of Python
        Assert.Equal(FindingKind.TheirsCrash, Assert.Single(result.Findings).Kind);
    }

    /// <summary>
    ///     Validates that many lint problems after the fix are limited.
    /// </summary>
    [Fact]
    public async Task FixChecker_CheckAsync_ManyProblemsAfterFix_AreLimited()
    {
        // Arrange: a text with fifty lines that each end in a space, and a fixer that changes nothing
        var text = "---\n" + string.Concat(Enumerable.Range(1, 50).Select(static i => $"k{i}: v \n"));

        // Act: check
        var result = await CheckAsync(text, new FakeFixer());

        // Assert: at most twenty problems are reported
        Assert.Equal(20, result.Findings.Count(static f => f.Kind == FindingKind.NotLintClean));
    }

    /// <summary>
    ///     Validates that the description of a difference names the first differing line.
    /// </summary>
    [Fact]
    public void FixChecker_DescribeDifference_DifferentLine_NamesTheLine()
    {
        // Arrange and act: two texts that differ on the second line
        var description = FixChecker.DescribeDifference("a\nb\nc", "a\nB\nc");

        // Assert: the line and both texts
        Assert.Equal("line 2: \"b\" became \"B\"", description);
    }

    /// <summary>
    ///     Validates that the description handles texts of different length.
    /// </summary>
    [Fact]
    public void FixChecker_DescribeDifference_DifferentLength_NamesTheLineCounts()
    {
        // Arrange and act: a text and the same text with an extra line
        var description = FixChecker.DescribeDifference("a\nb", "a\nb\nc");

        // Assert: the line counts
        Assert.Equal("the text has 2 lines and then 3 lines", description);
    }

    /// <summary>
    ///     Validates that the constructor rejects a non-positive timeout.
    /// </summary>
    [Fact]
    public void FixChecker_Constructor_NonPositiveTimeout_Throws()
    {
        // Arrange, act and assert: zero is not a time limit
        Assert.Throws<ArgumentOutOfRangeException>(() => new FixChecker(new FakeFixer(), new FakePyYamlLoader(), TimeSpan.Zero));
    }
}
