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
using DemaConsulting.YamlLint.Verify.Cli;
using DemaConsulting.YamlLint.Verify.Verification;

namespace DemaConsulting.YamlLint.Verify.Reporting;

/// <summary>
///     Writes the summary of a run to the console.
/// </summary>
/// <remarks>
///     The summary is derived from the <see cref="RunSummary"/> only. It is short on purpose: the Markdown report has
///     the evidence. Stateless and thread-safe.
/// </remarks>
internal static class ConsoleSummary
{
    /// <summary>
    ///     Writes the summary.
    /// </summary>
    /// <param name="output">The writer. Must not be null.</param>
    /// <param name="summary">The run. Must not be null.</param>
    /// <param name="baseDirectory">The directory that paths are shown relative to. Must not be null.</param>
    /// <param name="maxListed">The number of examples listed per kind and rule.</param>
    public static void Write(TextWriter output, RunSummary summary, string baseDirectory, int maxListed)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(summary);
        ArgumentNullException.ThrowIfNull(baseDirectory);

        var mode = summary.Mode == VerifyMode.LintDiff ? "lint-diff" : "fix-check";
        output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"YamlLint.Verify {mode}: {summary.FileCount} files x {summary.Configs.Count} configurations ({string.Join(", ", summary.Configs)}) in {summary.Elapsed:hh\\:mm\\:ss}"));
        output.WriteLine($"Reference: {summary.Reference}");
        if (summary.Abandoned > 0)
        {
            output.WriteLine($"Warning: {summary.Abandoned} worker(s) exceeded the time limit and were left running.");
        }

        if (summary.Mode == VerifyMode.LintDiff)
        {
            WriteLintDiff(output, summary);
        }
        else
        {
            WriteFixCheck(output, summary);
        }

        WriteSources(output, summary);
        WriteFindings(output, summary, baseDirectory, maxListed);
        foreach (var unused in summary.Suppressions.Unused)
        {
            output.WriteLine($"Note: the suppression \"{unused.Reason}\" covered nothing in this run.");
        }

        output.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"Result: {(summary.UnexpectedCount == 0 ? "PASSED" : "FAILED")} - {summary.UnexpectedCount} unexpected finding(s) in {summary.FailedPairCount} pair(s), {summary.SuppressedCount} suppressed."));
    }

    /// <summary>
    ///     Writes the per-rule agreement and the file buckets of lint-diff.
    /// </summary>
    /// <param name="output">The writer.</param>
    /// <param name="summary">The run.</param>
    private static void WriteLintDiff(TextWriter output, RunSummary summary)
    {
        var table = summary.RuleTable();
        foreach (var config in summary.Configs)
        {
            output.WriteLine();
            output.WriteLine($"Configuration {config}");
            output.WriteLine($"  {"rule",-26} {"matches",9} {"ours-only",10} {"theirs-only",12} {"suppressed",11} {"agreement",10}");
            foreach (var row in table.Where(r => r.Config == config))
            {
                output.WriteLine($"  {row.Rule,-26} {row.Matches,9} {row.OursOnly,10} {row.TheirsOnly,12} {row.Suppressed,11} {FindingGroups.Percent(row.Percent),10}");
            }

            var pairs = summary.PairsOf(config).ToList();
            var normal = pairs.Count(static p => p.Bucket == PairBucket.Normal);
            output.WriteLine($"  files: {pairs.Count} ({normal} valid, {pairs.Count(static p => p.Bucket == PairBucket.SyntaxError)} invalid for both, {pairs.Count(static p => p.Bucket == PairBucket.Incomplete)} incomplete); "
                + $"valid files that agree completely: {pairs.Count(static p => p.Bucket == PairBucket.Normal && !p.Failed)}; "
                + $"syntax mismatches: {pairs.SelectMany(static p => p.Findings).Count(static f => f.Kind == FindingKind.SyntaxMismatch)}");
            var notImplemented = summary.NotImplemented(config);
            if (notImplemented.Count > 0)
            {
                output.WriteLine("  yamllint problems of rules the library does not check: " + string.Join(", ", notImplemented.Select(static p => $"{p.Key} {p.Value}")));
            }
        }
    }

    /// <summary>
    ///     Writes the counts of fix-check per kind of finding.
    /// </summary>
    /// <param name="output">The writer.</param>
    /// <param name="summary">The run.</param>
    private static void WriteFixCheck(TextWriter output, RunSummary summary)
    {
        output.WriteLine();
        foreach (var config in summary.Configs)
        {
            var pairs = summary.PairsOf(config).ToList();
            output.WriteLine($"Configuration {config}: {pairs.Count} files, {pairs.Count(static p => p.Bucket == PairBucket.Normal && !p.Failed)} fixed correctly, "
                + $"{pairs.Count(static p => p.Bucket == PairBucket.SyntaxError)} invalid YAML (only checked for crashes), {pairs.Count(static p => p.Failed)} with problems");
            foreach (var group in pairs.SelectMany(static p => p.Findings).Where(static f => f.IsUnexpected).GroupBy(static f => f.Kind).OrderBy(static g => g.Key))
            {
                output.WriteLine($"  {group.Key.Name(),-22} {group.Count(),7}");
            }

            // The problems of the rules that the fixer leaves by design (report-only, or unsafe with the unsafe fixes off)
            var byDesign = pairs.SelectMany(static p => p.Findings).Where(static f => f.Kind == FindingKind.NotFixedByDesign)
                .GroupBy(static f => f.Rule, StringComparer.Ordinal).OrderBy(static g => g.Key, StringComparer.Ordinal).ToList();
            if (byDesign.Count > 0)
            {
                output.WriteLine($"  not fixed by design (expected): {string.Join(", ", byDesign.Select(static g => $"{g.Key} {g.Count()}"))}");
            }
        }
    }

    /// <summary>
    ///     Writes the results per corpus source.
    /// </summary>
    /// <param name="output">The writer.</param>
    /// <param name="summary">The run.</param>
    private static void WriteSources(TextWriter output, RunSummary summary)
    {
        output.WriteLine();
        output.WriteLine($"{"source",-34} {"files",7} {"pairs",7} {"with findings",14}");
        foreach (var group in summary.Groups())
        {
            output.WriteLine($"{group.Group.Source,-34} {group.Files,7} {group.Pairs,7} {group.FailedPairs,14}");
        }
    }

    /// <summary>
    ///     Writes the unexpected findings, grouped by kind and rule.
    /// </summary>
    /// <param name="output">The writer.</param>
    /// <param name="summary">The run.</param>
    /// <param name="baseDirectory">The directory that paths are shown relative to.</param>
    /// <param name="maxListed">The number of examples per group.</param>
    private static void WriteFindings(TextWriter output, RunSummary summary, string baseDirectory, int maxListed)
    {
        var groups = FindingGroups.Group(summary.Unexpected, Math.Min(maxListed, 5));
        if (groups.Count == 0)
        {
            return;
        }

        output.WriteLine();
        output.WriteLine("Unexpected findings (the Markdown report lists more):");
        foreach (var group in groups.Take(25))
        {
            output.WriteLine($"  {group.Kind.Name()} {(group.Rule.Length == 0 ? string.Empty : group.Rule)}: {group.Count} in {group.Files} file(s)");
            foreach (var example in group.Examples)
            {
                output.WriteLine($"    {FindingGroups.Line(example, baseDirectory)}");
            }
        }
    }
}
