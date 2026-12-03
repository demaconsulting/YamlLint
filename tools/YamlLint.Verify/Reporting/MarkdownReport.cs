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

using System.Globalization;
using System.Text;
using DemaConsulting.YamlLint.Verify.Cli;
using DemaConsulting.YamlLint.Verify.Verification;

namespace DemaConsulting.YamlLint.Verify.Reporting;

/// <summary>
///     Renders the Markdown report of a run.
/// </summary>
/// <remarks>
///     The report has the totals, the per-rule agreement (lint-diff) or the per-kind counts (fix-check), the
///     results per corpus source, the suppressed differences with their reasons, the informational findings and
///     the unexpected findings with examples. It is derived from the <see cref="RunSummary"/> only. Stateless and
///     thread-safe.
/// </remarks>
internal static class MarkdownReport
{
    /// <summary>
    ///     Renders the report.
    /// </summary>
    /// <param name="summary">The run. Must not be null.</param>
    /// <param name="baseDirectory">The directory that paths are shown relative to. Must not be null.</param>
    /// <param name="maxListed">The number of examples listed per kind and rule.</param>
    /// <returns>The Markdown text, ending with a newline.</returns>
    public static string Render(RunSummary summary, string baseDirectory, int maxListed)
    {
        ArgumentNullException.ThrowIfNull(summary);
        ArgumentNullException.ThrowIfNull(baseDirectory);
        var text = new StringBuilder();
        var mode = summary.Mode == VerifyMode.LintDiff ? "lint-diff" : "fix-check";
        text.AppendLine(CultureInfo.InvariantCulture, $"# YamlLint.Verify report: {mode}");
        text.AppendLine();
        text.AppendLine(CultureInfo.InvariantCulture, $"- **Result**: {(summary.UnexpectedCount == 0 ? "PASSED" : "FAILED")}");
        text.AppendLine(CultureInfo.InvariantCulture, $"- **Files**: {summary.FileCount}");
        text.AppendLine(CultureInfo.InvariantCulture, $"- **Configurations**: {string.Join(", ", summary.Configs)}");
        text.AppendLine(CultureInfo.InvariantCulture, $"- **Reference**: {summary.Reference}");
        text.AppendLine(CultureInfo.InvariantCulture, $"- **Duration**: {summary.Elapsed:hh\\:mm\\:ss}");
        text.AppendLine(CultureInfo.InvariantCulture, $"- **Unexpected findings**: {summary.UnexpectedCount} in {summary.FailedPairCount} pair(s)");
        text.AppendLine(CultureInfo.InvariantCulture, $"- **Suppressed (known intended differences)**: {summary.SuppressedCount}");
        if (summary.Abandoned > 0)
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"- **Workers left running after a timeout**: {summary.Abandoned}");
        }

        if (summary.Mode == VerifyMode.LintDiff)
        {
            RenderLintDiff(text, summary);
        }
        else
        {
            RenderFixCheck(text, summary);
        }

        RenderSources(text, summary);
        RenderSuppressed(text, summary, baseDirectory, maxListed);
        RenderFindings(text, summary, baseDirectory, maxListed);
        RenderInformational(text, summary, baseDirectory, maxListed);
        return text.ToString();
    }

    /// <summary>
    ///     Renders the per-rule agreement tables of lint-diff.
    /// </summary>
    /// <param name="text">The report.</param>
    /// <param name="summary">The run.</param>
    private static void RenderLintDiff(StringBuilder text, RunSummary summary)
    {
        var table = summary.RuleTable();
        foreach (var config in summary.Configs)
        {
            text.AppendLine();
            text.AppendLine(CultureInfo.InvariantCulture, $"## Agreement per rule: {config}");
            text.AppendLine();
            text.AppendLine("| Rule | Matches | Ours only | Theirs only | Suppressed | Agreement |");
            text.AppendLine("| --- | ---: | ---: | ---: | ---: | ---: |");
            foreach (var row in table.Where(r => r.Config == config))
            {
                text.AppendLine(CultureInfo.InvariantCulture, $"| {row.Rule} | {row.Matches} | {row.OursOnly} | {row.TheirsOnly} | {row.Suppressed} | {FindingGroups.Percent(row.Percent)} |");
            }

            var pairs = summary.PairsOf(config).ToList();
            text.AppendLine();
            text.AppendLine(CultureInfo.InvariantCulture, $"Files: {pairs.Count}; valid for both: {pairs.Count(static p => p.Bucket == PairBucket.Normal)}; valid files that agree completely: {pairs.Count(static p => p.Bucket == PairBucket.Normal && !p.Failed)}; "
                + $"invalid for both (compared separately): {pairs.Count(static p => p.Bucket == PairBucket.SyntaxError)}; "
                + $"syntax mismatches: {pairs.SelectMany(static p => p.Findings).Count(static f => f.Kind == FindingKind.SyntaxMismatch)}; "
                + $"incomplete (crash, timeout, unreadable): {pairs.Count(static p => p.Bucket == PairBucket.Incomplete)}.");
            var notImplemented = summary.NotImplemented(config);
            if (notImplemented.Count > 0)
            {
                text.AppendLine();
                text.AppendLine("Problems that yamllint reports for rules the library does not check (not compared): "
                    + string.Join(", ", notImplemented.Select(static p => $"{p.Key} {p.Value}")) + ".");
            }
        }
    }

    /// <summary>
    ///     Renders the per-kind counts of fix-check.
    /// </summary>
    /// <param name="text">The report.</param>
    /// <param name="summary">The run.</param>
    private static void RenderFixCheck(StringBuilder text, RunSummary summary)
    {
        text.AppendLine();
        text.AppendLine("## Fix check per configuration");
        text.AppendLine();
        text.AppendLine("| Configuration | Files | Fixed correctly | Invalid YAML | With problems |");
        text.AppendLine("| --- | ---: | ---: | ---: | ---: |");
        foreach (var config in summary.Configs)
        {
            var pairs = summary.PairsOf(config).ToList();
            text.AppendLine(CultureInfo.InvariantCulture, $"| {config} | {pairs.Count} | {pairs.Count(static p => p.Bucket == PairBucket.Normal && !p.Failed)} | {pairs.Count(static p => p.Bucket == PairBucket.SyntaxError)} | {pairs.Count(static p => p.Failed)} |");
        }

        text.AppendLine();
        text.AppendLine("| Kind | Findings |");
        text.AppendLine("| --- | ---: |");
        foreach (var group in summary.Unexpected.GroupBy(static f => f.Kind).OrderBy(static g => g.Key))
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"| {group.Key.Name()} | {group.Count()} |");
        }

        // The problems of the rules that the fixer leaves by design are expected, so they are counted here, not failures
        var byDesign = summary.Pairs.SelectMany(static p => p.Findings).Where(static f => f.Kind == FindingKind.NotFixedByDesign)
            .GroupBy(static f => f.Rule, StringComparer.Ordinal).OrderBy(static g => g.Key, StringComparer.Ordinal).ToList();
        if (byDesign.Count > 0)
        {
            text.AppendLine();
            text.AppendLine("Not fixed by design (report-only rules, and unsafe rules when the unsafe fixes are off; expected):");
            text.AppendLine();
            text.AppendLine("| Rule | Problems left |");
            text.AppendLine("| --- | ---: |");
            foreach (var group in byDesign)
            {
                text.AppendLine(CultureInfo.InvariantCulture, $"| {group.Key} | {group.Count()} |");
            }
        }
    }

    /// <summary>
    ///     Renders the results per corpus source.
    /// </summary>
    /// <param name="text">The report.</param>
    /// <param name="summary">The run.</param>
    private static void RenderSources(StringBuilder text, RunSummary summary)
    {
        text.AppendLine();
        text.AppendLine("## Results per corpus source");
        text.AppendLine();
        text.AppendLine("| Source | Files | Pairs | Pairs with unexpected findings |");
        text.AppendLine("| --- | ---: | ---: | ---: |");
        foreach (var group in summary.Groups())
        {
            text.AppendLine(CultureInfo.InvariantCulture, $"| {group.Group.Source} | {group.Files} | {group.Pairs} | {group.FailedPairs} |");
        }
    }

    /// <summary>
    ///     Renders the suppressed differences with the reason of each suppression.
    /// </summary>
    /// <param name="text">The report.</param>
    /// <param name="summary">The run.</param>
    /// <param name="baseDirectory">The directory that paths are shown relative to.</param>
    /// <param name="maxListed">The number of examples per group.</param>
    private static void RenderSuppressed(StringBuilder text, RunSummary summary, string baseDirectory, int maxListed)
    {
        var suppressed = summary.Pairs.SelectMany(static p => p.Findings).Where(static f => f.IsSuppressed).ToList();
        if (suppressed.Count == 0 && summary.Suppressions.Unused.Count == 0)
        {
            return;
        }

        text.AppendLine();
        text.AppendLine("## Known intended differences (suppressed)");
        foreach (var byReason in suppressed.GroupBy(static f => f.SuppressionReason!).OrderBy(static g => g.Key, StringComparer.Ordinal))
        {
            text.AppendLine();
            text.AppendLine(CultureInfo.InvariantCulture, $"**{byReason.Key}** ({byReason.Count()} finding(s))");
            text.AppendLine();
            foreach (var example in byReason.OrderBy(static f => f.Path, StringComparer.Ordinal).ThenBy(static f => f.Line).Take(maxListed))
            {
                text.AppendLine(CultureInfo.InvariantCulture, $"- `{example.Kind.Name()}` {Escape(FindingGroups.Line(example, baseDirectory))}");
            }
        }

        foreach (var unused in summary.Suppressions.Unused)
        {
            text.AppendLine();
            text.AppendLine(CultureInfo.InvariantCulture, $"Unused suppression (covered nothing in this run): {Escape(unused.Reason)}");
        }
    }

    /// <summary>
    ///     Renders the unexpected findings with examples.
    /// </summary>
    /// <param name="text">The report.</param>
    /// <param name="summary">The run.</param>
    /// <param name="baseDirectory">The directory that paths are shown relative to.</param>
    /// <param name="maxListed">The number of examples per group.</param>
    private static void RenderFindings(StringBuilder text, RunSummary summary, string baseDirectory, int maxListed)
    {
        var groups = FindingGroups.Group(summary.Unexpected, maxListed);
        text.AppendLine();
        text.AppendLine("## Unexpected findings");
        if (groups.Count == 0)
        {
            text.AppendLine();
            text.AppendLine("None.");
            return;
        }

        foreach (var group in groups)
        {
            text.AppendLine();
            text.AppendLine(CultureInfo.InvariantCulture, $"### {group.Kind.Name()}{(group.Rule.Length == 0 ? string.Empty : " / " + group.Rule)}: {group.Count} in {group.Files} file(s)");
            text.AppendLine();
            foreach (var example in group.Examples)
            {
                text.AppendLine(CultureInfo.InvariantCulture, $"- {Escape(FindingGroups.Line(example, baseDirectory))}");
            }
        }
    }

    /// <summary>
    ///     Renders the informational findings: counts and a few examples.
    /// </summary>
    /// <param name="text">The report.</param>
    /// <param name="summary">The run.</param>
    /// <param name="baseDirectory">The directory that paths are shown relative to.</param>
    /// <param name="maxListed">The number of examples per group.</param>
    private static void RenderInformational(StringBuilder text, RunSummary summary, string baseDirectory, int maxListed)
    {
        var informational = summary.Pairs.SelectMany(static p => p.Findings).Where(static f => !f.Kind.IsFailure()).ToList();
        if (informational.Count == 0)
        {
            return;
        }

        text.AppendLine();
        text.AppendLine("## Informational (never fail a run)");
        foreach (var group in FindingGroups.Group(informational, Math.Min(maxListed, 8)))
        {
            text.AppendLine();
            text.AppendLine(CultureInfo.InvariantCulture, $"### {group.Kind.Name()}{(group.Rule.Length == 0 ? string.Empty : " / " + group.Rule)}: {group.Count} in {group.Files} file(s)");
            text.AppendLine();
            foreach (var example in group.Examples)
            {
                text.AppendLine(CultureInfo.InvariantCulture, $"- {Escape(FindingGroups.Line(example, baseDirectory))}");
            }
        }
    }

    /// <summary>
    ///     Escapes text so that it shows literally in Markdown.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The text with the characters that Markdown reads as markup escaped; very long text is shortened.</returns>
    private static string Escape(string text)
    {
        var shortened = text.Length > 400 ? text[..400] + "..." : text;
        var escaped = new StringBuilder(shortened.Length + 8);
        foreach (var c in shortened)
        {
            if (c is '\\' or '`' or '*' or '_' or '<' or '>' or '|' or '[' or ']' or '#')
            {
                escaped.Append('\\');
            }

            escaped.Append(c);
        }

        return escaped.ToString();
    }
}
