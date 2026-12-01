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

using DemaConsulting.YamlLint.Verify.Cli;
using DemaConsulting.YamlLint.Verify.Reporting;
using DemaConsulting.YamlLint.Verify.Verification;

namespace DemaConsulting.YamlLint.Verify.Tests.Reporting;

/// <summary>
///     Unit tests for <see cref="RunSummary"/>, <see cref="ConsoleSummary"/>, <see cref="MarkdownReport"/> and <see cref="FindingGroups"/>.
/// </summary>
public class ReportTests
{
    /// <summary>
    ///     The base directory of the tests.
    /// </summary>
    private static readonly string Base = Path.GetFullPath("/repo");

    /// <summary>
    ///     Creates the full path of a file below the base directory.
    /// </summary>
    /// <param name="relative">The relative path.</param>
    /// <returns>The full path.</returns>
    private static string P(string relative) => Path.Combine(Base, relative.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>
    ///     Creates a lint-diff summary with one agreeing file, one with differences, one invalid for both and one suppressed difference.
    /// </summary>
    /// <returns>The summary.</returns>
    private static RunSummary LintDiffSummary()
    {
        var good = PairResult.Of(P(".corpus/spec/yts/files/A/in.yaml"), "default", PairBucket.Normal, []) with { Matches = new Dictionary<string, int> { ["colons"] = 8 } };
        var differs = new PairResult(
            P(".corpus/realworld/k8s/files/a.yaml"),
            "default",
            PairBucket.Normal,
            [
                new Finding(P(".corpus/realworld/k8s/files/a.yaml"), "default", FindingKind.OursOnly, "colons", 3, 9, "ours only: [error] \"too many\" <b>"),
                new Finding(P(".corpus/realworld/k8s/files/a.yaml"), "default", FindingKind.TheirsOnly, "commas", 4, 1, "theirs only"),
                new Finding(P(".corpus/realworld/k8s/files/a.yaml"), "default", FindingKind.OursOnly, "hyphens", 5, 1, "known", "intended: tabs"),
                new Finding(P(".corpus/realworld/k8s/files/a.yaml"), "default", FindingKind.MessageDiffers, "colons", 6, 1, "wording")
            ],
            new Dictionary<string, int> { ["colons"] = 2 },
            new Dictionary<string, int> { ["indentation"] = 7 });
        var syntax = PairResult.Of(P(".corpus/spec/yts/files/B/in.yaml"), "default", PairBucket.SyntaxError, []);
        return new RunSummary(
            VerifyMode.LintDiff,
            ["default"],
            3,
            [good, differs, syntax],
            TimeSpan.FromSeconds(75),
            0,
            null,
            ["colons", "commas", "hyphens"],
            SuppressionSet.Parse("""{ "suppressions": [ { "reason": "unused entry" } ] }""", "s.json"),
            "yamllint 1.38.0");
    }

    /// <summary>
    ///     Validates that the rule table counts matches, ours-only, theirs-only and suppressed problems per rule.
    /// </summary>
    [Fact]
    public void RunSummary_RuleTable_CountsEveryColumnPerRule()
    {
        // Arrange: the summary
        var summary = LintDiffSummary();

        // Act: build the table
        var table = summary.RuleTable();

        // Assert: one row per rule with the counts
        Assert.Equal(new RuleAgreement("default", "colons", 10, 1, 0, 0), table.Single(static r => r.Rule == "colons"));
        Assert.Equal(new RuleAgreement("default", "commas", 0, 0, 1, 0), table.Single(static r => r.Rule == "commas"));
        Assert.Equal(new RuleAgreement("default", "hyphens", 0, 0, 0, 1), table.Single(static r => r.Rule == "hyphens"));
    }

    /// <summary>
    ///     Validates the agreement percentage, including a rule without any problem.
    /// </summary>
    [Fact]
    public void RuleAgreement_Percent_IsMatchesOverTotalAndHundredWhenEmpty()
    {
        // Arrange and act and assert: the share, and 100 for no problems
        Assert.Equal(75.0, new RuleAgreement("c", "r", 3, 1, 0, 0).Percent);
        Assert.Equal(100.0, new RuleAgreement("c", "r", 0, 0, 0, 0).Percent);
        Assert.Equal(0.0, new RuleAgreement("c", "r", 0, 1, 0, 0).Percent);
        Assert.Equal(4, new RuleAgreement("c", "r", 1, 1, 1, 1).Total);
    }

    /// <summary>
    ///     Validates the counts and the exit code of the summary.
    /// </summary>
    [Fact]
    public void RunSummary_Counts_SeparateUnexpectedFromSuppressedAndInformational()
    {
        // Arrange: the summary
        var summary = LintDiffSummary();

        // Act and assert: two unexpected, one suppressed, one failed pair and exit code 1
        Assert.Equal(2, summary.UnexpectedCount);
        Assert.Equal(1, summary.SuppressedCount);
        Assert.Equal(1, summary.FailedPairCount);
        Assert.Equal(VerifyApplication.Failed, summary.ExitCode);
    }

    /// <summary>
    ///     Validates that a summary without unexpected findings exits with 0.
    /// </summary>
    [Fact]
    public void RunSummary_ExitCode_NoUnexpectedFindings_IsZero()
    {
        // Arrange: a summary with a clean pair only
        var summary = LintDiffSummary() with { Pairs = [PairResult.Of(P("a.yaml"), "default", PairBucket.Normal, [])] };

        // Act and assert: passed
        Assert.Equal(VerifyApplication.Passed, summary.ExitCode);
    }

    /// <summary>
    ///     Validates that the problems of rules the library does not check are summed per rule.
    /// </summary>
    [Fact]
    public void RunSummary_NotImplemented_SumsPerRule()
    {
        // Arrange and act: the not implemented counts
        var counts = LintDiffSummary().NotImplemented("default");

        // Assert: indentation 7
        Assert.Equal([new KeyValuePair<string, int>("indentation", 7)], counts);
    }

    /// <summary>
    ///     Validates that the results are grouped per corpus source.
    /// </summary>
    [Fact]
    public void RunSummary_Groups_OneEntryPerCorpusSource()
    {
        // Arrange and act: the groups
        var groups = LintDiffSummary().Groups();

        // Assert: two sources with their files, pairs and failed pairs
        Assert.Equal(["realworld/k8s", "spec/yts"], groups.Select(static g => g.Group.Source));
        Assert.Equal(new GroupSummary(groups[0].Group, 1, 1, 1), groups[0]);
        Assert.Equal(2, groups[1].Files);
        Assert.Equal(0, groups[1].FailedPairs);
    }

    /// <summary>
    ///     Validates that the console summary shows the table, the sources, the examples and the verdict.
    /// </summary>
    [Fact]
    public void ConsoleSummary_Write_LintDiff_ShowsTableSourcesExamplesAndVerdict()
    {
        // Arrange: the summary and a writer
        using var output = new StringWriter();

        // Act: write
        ConsoleSummary.Write(output, LintDiffSummary(), Base, 10);
        var text = output.ToString();

        // Assert: the pieces are there
        Assert.Contains("Configuration default", text, StringComparison.Ordinal);
        Assert.Contains("colons", text, StringComparison.Ordinal);
        Assert.Contains("realworld/k8s", text, StringComparison.Ordinal);
        Assert.Contains(".corpus/realworld/k8s/files/a.yaml:3:9", text, StringComparison.Ordinal);
        Assert.Contains("indentation 7", text, StringComparison.Ordinal);
        Assert.Contains("unused entry", text, StringComparison.Ordinal);
        Assert.Contains("Result: FAILED - 2 unexpected finding(s) in 1 pair(s), 1 suppressed.", text, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a passing run says so.
    /// </summary>
    [Fact]
    public void ConsoleSummary_Write_NoFindings_SaysPassed()
    {
        // Arrange: a clean summary
        var summary = LintDiffSummary() with { Pairs = [PairResult.Of(P("a.yaml"), "default", PairBucket.Normal, [])], Suppressions = SuppressionSet.Empty };
        using var output = new StringWriter();

        // Act: write
        ConsoleSummary.Write(output, summary, Base, 10);

        // Assert: passed
        Assert.Contains("Result: PASSED", output.ToString(), StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the console summary of fix-check lists the findings per kind.
    /// </summary>
    [Fact]
    public void ConsoleSummary_Write_FixCheck_ListsKinds()
    {
        // Arrange: a fix-check summary with one data change
        var pair = PairResult.Of(P("a.yaml"), "default", PairBucket.Normal, [new Finding(P("a.yaml"), "default", FindingKind.DataChanged, string.Empty, 0, 0, "the data differs")]);
        var summary = new RunSummary(VerifyMode.FixCheck, ["default"], 1, [pair], TimeSpan.Zero, 2, null, [], SuppressionSet.Empty, "fixer: fake");
        using var output = new StringWriter();

        // Act: write
        ConsoleSummary.Write(output, summary, Base, 10);
        var text = output.ToString();

        // Assert: kind, abandoned workers and the verdict
        Assert.Contains("data-changed", text, StringComparison.Ordinal);
        Assert.Contains("2 worker(s) exceeded", text, StringComparison.Ordinal);
        Assert.Contains("FAILED", text, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the Markdown report has the tables, the suppressed differences with reasons and escaped examples.
    /// </summary>
    [Fact]
    public void MarkdownReport_Render_LintDiff_HasTablesReasonsAndEscapedExamples()
    {
        // Arrange and act: render
        var markdown = MarkdownReport.Render(LintDiffSummary(), Base, 10);

        // Assert: the sections and the content
        Assert.StartsWith("# YamlLint.Verify report: lint-diff", markdown, StringComparison.Ordinal);
        Assert.Contains("## Agreement per rule: default", markdown, StringComparison.Ordinal);
        Assert.Contains("| colons | 10 | 1 | 0 | 0 | 90.90% |", markdown, StringComparison.Ordinal);
        Assert.Contains("## Results per corpus source", markdown, StringComparison.Ordinal);
        Assert.Contains("**intended: tabs** (1 finding(s))", markdown, StringComparison.Ordinal);
        Assert.Contains("Unused suppression", markdown, StringComparison.Ordinal);
        Assert.Contains("### ours-only / colons: 1 in 1 file(s)", markdown, StringComparison.Ordinal);
        Assert.Contains("\\<b\\>", markdown, StringComparison.Ordinal);
        Assert.Contains("## Informational", markdown, StringComparison.Ordinal);
        Assert.Contains("indentation 7", markdown, StringComparison.Ordinal);
        Assert.EndsWith("\n", markdown, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the report of a clean run says there are no unexpected findings.
    /// </summary>
    [Fact]
    public void MarkdownReport_Render_NoFindings_SaysNone()
    {
        // Arrange: a clean fix-check summary
        var summary = new RunSummary(VerifyMode.FixCheck, ["default"], 1, [PairResult.Of(P("a.yaml"), "default", PairBucket.Normal, [])], TimeSpan.Zero, 0, null, [], SuppressionSet.Empty, "fixer: fake");

        // Act: render
        var markdown = MarkdownReport.Render(summary, Base, 10);

        // Assert: passed with no findings
        Assert.Contains("**Result**: PASSED", markdown, StringComparison.Ordinal);
        Assert.Contains("None.", markdown, StringComparison.Ordinal);
        Assert.Contains("## Fix check per configuration", markdown, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the examples of a group are limited and ordered by path and line.
    /// </summary>
    [Fact]
    public void FindingGroups_Group_LimitsExamplesAndOrdersLargestFirst()
    {
        // Arrange: five ours-only findings of one rule and one finding of another rule
        var findings = Enumerable.Range(1, 5)
            .Select(i => new Finding(P($"f{6 - i}.yaml"), "default", FindingKind.OursOnly, "colons", i, 1, "d"))
            .Append(new Finding(P("g.yaml"), "default", FindingKind.TheirsOnly, "commas", 1, 1, "d"))
            .ToList();

        // Act: group with at most two examples
        var groups = FindingGroups.Group(findings, 2);

        // Assert: the larger group first, two examples ordered by path, counts complete
        Assert.Equal(2, groups.Count);
        Assert.Equal((FindingKind.OursOnly, "colons", 5, 5), (groups[0].Kind, groups[0].Rule, groups[0].Count, groups[0].Files));
        Assert.Equal([P("f1.yaml"), P("f2.yaml")], groups[0].Examples.Select(static e => e.Path));
    }

    /// <summary>
    ///     Validates that the same place under several configurations is one example that names them all.
    /// </summary>
    [Fact]
    public void FindingGroups_Group_SamePlaceUnderSeveralConfigs_IsOneExample()
    {
        // Arrange: one finding under three configurations
        var findings = new[] { "default", "relaxed", "repo" }
            .Select(config => new Finding(P("a.yaml"), config, FindingKind.OursOnly, "colons", 2, 3, "d"))
            .ToList();

        // Act: group
        var group = Assert.Single(FindingGroups.Group(findings, 5));

        // Assert: three findings, one example that names the configurations
        Assert.Equal(3, group.Count);
        Assert.Equal("default,relaxed,repo", Assert.Single(group.Examples).Config);
    }

    /// <summary>
    ///     Validates that a finding line has the display path, the position, the configuration and the detail on one line.
    /// </summary>
    [Fact]
    public void FindingGroups_Line_ShowsPathPositionConfigAndSingleLineDetail()
    {
        // Arrange: a finding whose detail has a line break, and one without a position
        var withPosition = new Finding(P("a/b.yaml"), "relaxed", FindingKind.OursOnly, "colons", 3, 9, "one\r\ntwo");
        var withoutPosition = new Finding(P("a/b.yaml"), "relaxed", FindingKind.FixCrash, string.Empty, 0, 0, "boom");

        // Act and assert: the lines
        Assert.Equal("a/b.yaml:3:9 [relaxed] one  two", FindingGroups.Line(withPosition, Base));
        Assert.Equal("a/b.yaml [relaxed] boom", FindingGroups.Line(withoutPosition, Base));
    }

    /// <summary>
    ///     Validates that percentages are rounded down so that a near miss does not show as 100.
    /// </summary>
    /// <param name="percent">The percentage.</param>
    /// <param name="expected">The text.</param>
    [Theory]
    [InlineData(100.0, "100.00%")]
    [InlineData(99.996, "99.99%")]
    [InlineData(0.0, "0.00%")]
    [InlineData(66.666, "66.66%")]
    public void FindingGroups_Percent_RoundsDown(double percent, string expected)
    {
        // Arrange, act and assert: the text
        Assert.Equal(expected, FindingGroups.Percent(percent));
    }
}
