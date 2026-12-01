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
using DemaConsulting.YamlLint.Verify.Corpus;

namespace DemaConsulting.YamlLint.Verify.Verification;

/// <summary>
///     The agreement of the two linters for one rule under one configuration.
/// </summary>
/// <param name="Config">The configuration.</param>
/// <param name="Rule">The rule.</param>
/// <param name="Matches">The problems both report.</param>
/// <param name="OursOnly">The problems only the library reports (not suppressed).</param>
/// <param name="TheirsOnly">The problems only yamllint reports (not suppressed).</param>
/// <param name="Suppressed">The differences that a suppression covers.</param>
internal sealed record RuleAgreement(string Config, string Rule, int Matches, int OursOnly, int TheirsOnly, int Suppressed)
{
    /// <summary>
    ///     Gets the number of problems that either side reports.
    /// </summary>
    public int Total => Matches + OursOnly + TheirsOnly + Suppressed;

    /// <summary>
    ///     Gets the share of the problems that both sides report, as a percentage; 100 when there are none.
    /// </summary>
    public double Percent => Total == 0 ? 100.0 : 100.0 * Matches / Total;
}

/// <summary>
///     The results of the files of one corpus group.
/// </summary>
/// <param name="Group">The group.</param>
/// <param name="Files">The number of files in the group.</param>
/// <param name="Pairs">The number of (file, configuration) pairs verified.</param>
/// <param name="FailedPairs">The number of pairs with an unexpected finding.</param>
internal sealed record GroupSummary(CorpusGroup Group, int Files, int Pairs, int FailedPairs);

/// <summary>
///     The totals and the evidence of a run.
/// </summary>
/// <remarks>
///     Everything the console summary and the Markdown report show is derived from this record, so the two cannot
///     disagree. Immutable.
/// </remarks>
/// <param name="Mode">The mode that ran.</param>
/// <param name="Configs">The names of the configurations, in order.</param>
/// <param name="FileCount">The number of files verified.</param>
/// <param name="Pairs">The result of every (file, configuration) pair, ordered by path and configuration.</param>
/// <param name="Elapsed">The duration of the run.</param>
/// <param name="Abandoned">The number of workers that exceeded the time limit and were left behind.</param>
/// <param name="DemaRoot">The full path of the DEMA root when the DEMA repositories were verified; otherwise <see langword="null"/>.</param>
/// <param name="ImplementedRules">The ids of the rules that the library checks, in order.</param>
/// <param name="Suppressions">The suppressions that were applied.</param>
/// <param name="Reference">What the library was compared with or fixed by, for the report (the yamllint version, the fixer).</param>
internal sealed record RunSummary(
    VerifyMode Mode,
    IReadOnlyList<string> Configs,
    int FileCount,
    IReadOnlyList<PairResult> Pairs,
    TimeSpan Elapsed,
    int Abandoned,
    string? DemaRoot,
    IReadOnlyList<string> ImplementedRules,
    SuppressionSet Suppressions,
    string Reference)
{
    /// <summary>
    ///     Gets the number of unexpected findings: failures that no suppression covers.
    /// </summary>
    public int UnexpectedCount => Pairs.Sum(static p => p.Findings.Count(static f => f.IsUnexpected));

    /// <summary>
    ///     Gets the number of failures that a suppression covers.
    /// </summary>
    public int SuppressedCount => Pairs.Sum(static p => p.Findings.Count(static f => f.IsSuppressed));

    /// <summary>
    ///     Gets the number of pairs that have an unexpected finding.
    /// </summary>
    public int FailedPairCount => Pairs.Count(static p => p.Failed);

    /// <summary>
    ///     Gets the exit code of the run: 0 without unexpected findings, 1 with.
    /// </summary>
    public int ExitCode => UnexpectedCount == 0 ? VerifyApplication.Passed : VerifyApplication.Failed;

    /// <summary>
    ///     Gets the pairs of one configuration.
    /// </summary>
    /// <param name="config">The configuration name.</param>
    /// <returns>The pairs, in order.</returns>
    public IEnumerable<PairResult> PairsOf(string config) => Pairs.Where(p => string.Equals(p.Config, config, StringComparison.Ordinal));

    /// <summary>
    ///     Gets the unexpected findings of every pair, in path order.
    /// </summary>
    public IEnumerable<Finding> Unexpected => Pairs.SelectMany(static p => p.Findings).Where(static f => f.IsUnexpected);

    /// <summary>
    ///     Gets the agreement per rule and configuration for lint-diff: one row for every implemented rule and configuration.
    /// </summary>
    /// <returns>The rows, ordered by configuration (in the order of the run) and rule.</returns>
    public IReadOnlyList<RuleAgreement> RuleTable()
    {
        var rows = new List<RuleAgreement>();
        foreach (var config in Configs)
        {
            var pairs = PairsOf(config).ToList();
            var rules = ImplementedRules
                .Concat(pairs.SelectMany(static p => p.Matches.Keys))
                .Concat(pairs.SelectMany(static p => p.Findings).Where(static f => f.Kind is FindingKind.OursOnly or FindingKind.TheirsOnly).Select(static f => f.Rule))
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal);
            foreach (var rule in rules)
            {
                var findings = pairs.SelectMany(static p => p.Findings).Where(f => f.Rule == rule).ToList();
                rows.Add(new RuleAgreement(
                    config,
                    rule,
                    pairs.Sum(p => p.Matches.GetValueOrDefault(rule)),
                    findings.Count(static f => f.Kind == FindingKind.OursOnly && f.IsUnexpected),
                    findings.Count(static f => f.Kind == FindingKind.TheirsOnly && f.IsUnexpected),
                    findings.Count(static f => f.Kind is FindingKind.OursOnly or FindingKind.TheirsOnly && f.IsSuppressed)));
            }
        }

        return rows;
    }

    /// <summary>
    ///     Gets the problems of rules that the library does not check, as yamllint reports them.
    /// </summary>
    /// <param name="config">The configuration name.</param>
    /// <returns>The number of problems per rule, ordered by rule.</returns>
    public IReadOnlyList<KeyValuePair<string, int>> NotImplemented(string config) =>
    [
        .. PairsOf(config)
            .SelectMany(static p => p.NotImplemented)
            .GroupBy(static pair => pair.Key, StringComparer.Ordinal)
            .Select(static g => new KeyValuePair<string, int>(g.Key, g.Sum(static pair => pair.Value)))
            .OrderBy(static pair => pair.Key, StringComparer.Ordinal)
    ];

    /// <summary>
    ///     Gets the results per corpus source.
    /// </summary>
    /// <returns>One summary per source, ordered by source.</returns>
    public IReadOnlyList<GroupSummary> Groups() =>
    [
        .. Pairs
            .GroupBy(p => CorpusGroup.Of(p.Path, DemaRoot))
            .OrderBy(static g => g.Key.Source, StringComparer.Ordinal)
            .Select(static g => new GroupSummary(g.Key, g.Select(static p => p.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count(), g.Count(), g.Count(static p => p.Failed)))
    ];
}
