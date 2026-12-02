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
using DemaConsulting.YamlLint.Verify.Python;
using DemaConsulting.YamlLint.Verify.Verification;

namespace DemaConsulting.YamlLint.Verify.Checks;

/// <summary>
///     Compares the problems of the library with the problems of Python yamllint for one file and configuration.
/// </summary>
/// <remarks>
///     <para>
///         Two problems are the same when line, column, rule and level are the same; the message is compared only
///         for problems that are otherwise the same and a difference is informational. Problems of rules that the
///         library does not check are counted per rule but never compared. A file that both call invalid YAML is
///         <see cref="PairBucket.SyntaxError"/>: its other differences are informational, because the two parsers
///         recover differently. A file that only one calls invalid is a <see cref="FindingKind.SyntaxMismatch"/>,
///         and its other differences are informational too, because a side that stops at a syntax error checks no
///         token after it, and yamllint drops the one problem at the error.
///     </para>
///     <para>
///         Pure and thread-safe; it neither reads files nor runs Python.
///     </para>
/// </remarks>
internal static class LintDiffChecker
{
    /// <summary>
    ///     The rule id of invalid YAML.
    /// </summary>
    internal const string SyntaxRule = "syntax";

    /// <summary>
    ///     The most informational findings recorded for one file in a file that both call invalid.
    /// </summary>
    private const int MaxSyntaxFileFindings = 20;

    /// <summary>
    ///     Compares the two sides.
    /// </summary>
    /// <param name="path">The full path of the file. Must not be null.</param>
    /// <param name="config">The name of the configuration. Must not be null.</param>
    /// <param name="ours">The problems of the library. Must not be null.</param>
    /// <param name="theirs">The problems of yamllint. Must not be null.</param>
    /// <param name="implementedRules">The ids of the rules that the library checks. Must not be null.</param>
    /// <returns>The result of the comparison.</returns>
    public static PairResult Compare(
        string path,
        string config,
        IReadOnlyList<LintProblem> ours,
        IReadOnlyList<TheirProblem> theirs,
        IReadOnlySet<string> implementedRules)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(ours);
        ArgumentNullException.ThrowIfNull(theirs);
        ArgumentNullException.ThrowIfNull(implementedRules);

        var oursSyntax = ours.Where(static p => p.RuleId == SyntaxRule).ToList();
        var theirsSyntax = theirs.Where(static p => p.Rule == SyntaxRule).ToList();
        var notImplemented = theirs
            .Where(p => p.Rule != SyntaxRule && !implementedRules.Contains(p.Rule))
            .GroupBy(static p => p.Rule.Length == 0 ? "(no rule)" : p.Rule, StringComparer.Ordinal)
            .ToDictionary(static g => g.Key, static g => g.Count(), StringComparer.Ordinal);

        var findings = new List<Finding>();
        var matches = new Dictionary<string, int>(StringComparer.Ordinal);

        // The other problems are compared whatever the syntax result is; they only count as failures in a file that both
        // call valid. Where either side stops at a syntax error the two do not read the same document: the side that
        // stops checks no token after the error and yamllint drops the one problem at the error, so every difference
        // in such a file is informational, and the syntax disagreement itself is the finding
        var syntaxFile = oursSyntax.Count > 0 || theirsSyntax.Count > 0;
        var bothSyntax = oursSyntax.Count > 0 && theirsSyntax.Count > 0;
        var oursOthers = ours.Where(static p => p.RuleId != SyntaxRule).Select(static p => new Side(p.Line, p.Column, p.RuleId, p.Level.ToString().ToLowerInvariant(), p.Message)).ToList();
        var theirsOthers = theirs.Where(p => p.Rule != SyntaxRule && implementedRules.Contains(p.Rule)).Select(static p => new Side(p.Line, p.Column, p.Rule, p.Level, p.Message)).ToList();
        CompareSides(path, config, oursOthers, theirsOthers, syntaxFile, findings, matches);

        if (bothSyntax)
        {
            // Both parsers reject the file; where they stop can differ, which is informational
            if (oursSyntax[0].Line != theirsSyntax[0].Line)
            {
                findings.Add(new Finding(
                    path,
                    config,
                    FindingKind.SyntaxPositionDiffers,
                    SyntaxRule,
                    oursSyntax[0].Line,
                    oursSyntax[0].Column,
                    $"ours {oursSyntax[0].Line}:{oursSyntax[0].Column} \"{oursSyntax[0].Message}\" / theirs {theirsSyntax[0].Line}:{theirsSyntax[0].Column} \"{theirsSyntax[0].Message}\""));
            }

            return new PairResult(path, config, PairBucket.SyntaxError, findings, new Dictionary<string, int>(), notImplemented);
        }

        if (oursSyntax.Count > 0 != theirsSyntax.Count > 0)
        {
            var side = oursSyntax.Count > 0
                ? $"only the library calls it invalid: {oursSyntax[0].Line}:{oursSyntax[0].Column} \"{oursSyntax[0].Message}\""
                : $"only yamllint calls it invalid: {theirsSyntax[0].Line}:{theirsSyntax[0].Column} \"{theirsSyntax[0].Message}\"";
            var first = oursSyntax.Count > 0 ? (oursSyntax[0].Line, oursSyntax[0].Column) : (theirsSyntax[0].Line, theirsSyntax[0].Column);
            findings.Insert(0, new Finding(path, config, FindingKind.SyntaxMismatch, SyntaxRule, first.Item1, first.Item2, side));
        }

        return new PairResult(path, config, PairBucket.Normal, findings, matches, notImplemented);
    }

    /// <summary>
    ///     Compares the problems of the rules that both sides could report, as a multiset.
    /// </summary>
    /// <param name="path">The full path of the file.</param>
    /// <param name="config">The name of the configuration.</param>
    /// <param name="ours">The problems of the library.</param>
    /// <param name="theirs">The problems of yamllint.</param>
    /// <param name="syntaxFile">Whether either side calls the file invalid, which makes differences informational.</param>
    /// <param name="findings">Receives the findings.</param>
    /// <param name="matches">Receives the number of matching problems per rule.</param>
    private static void CompareSides(
        string path,
        string config,
        List<Side> ours,
        List<Side> theirs,
        bool syntaxFile,
        List<Finding> findings,
        Dictionary<string, int> matches)
    {
        var remaining = theirs
            .GroupBy(static s => s.Key)
            .ToDictionary(static g => g.Key, static g => new Queue<Side>(g));
        var oursOnly = new List<Side>();
        foreach (var side in ours)
        {
            if (remaining.TryGetValue(side.Key, out var queue) && queue.Count > 0)
            {
                var other = queue.Dequeue();
                matches[side.Rule] = matches.GetValueOrDefault(side.Rule) + 1;
                if (!string.Equals(side.Message, other.Message, StringComparison.Ordinal))
                {
                    findings.Add(new Finding(path, config, FindingKind.MessageDiffers, side.Rule, side.Line, side.Column, $"ours \"{side.Message}\" / theirs \"{other.Message}\""));
                }
            }
            else
            {
                oursOnly.Add(side);
            }
        }

        var theirsOnly = remaining.Values.SelectMany(static q => q).OrderBy(static s => s.Line).ThenBy(static s => s.Column).ToList();
        var added = 0;
        foreach (var side in oursOnly.Select(s => (Side: s, Kind: FindingKind.OursOnly)).Concat(theirsOnly.Select(s => (Side: s, Kind: FindingKind.TheirsOnly))))
        {
            var kind = syntaxFile ? FindingKind.SyntaxFileDifference : side.Kind;
            if (syntaxFile && ++added > MaxSyntaxFileFindings)
            {
                break;
            }

            var who = side.Kind == FindingKind.OursOnly ? "ours" : "theirs";
            findings.Add(new Finding(path, config, kind, side.Side.Rule, side.Side.Line, side.Side.Column, $"{who} only: [{side.Side.Level}] \"{side.Side.Message}\""));
        }
    }

    /// <summary>
    ///     One problem of one side, reduced to what is compared.
    /// </summary>
    /// <param name="Line">The line.</param>
    /// <param name="Column">The column.</param>
    /// <param name="Rule">The rule.</param>
    /// <param name="Level">The level, <c>error</c> or <c>warning</c>.</param>
    /// <param name="Message">The message.</param>
    private sealed record Side(int Line, int Column, string Rule, string Level, string Message)
    {
        /// <summary>
        ///     Gets what makes two problems the same.
        /// </summary>
        public (int, int, string, string) Key => (Line, Column, Rule, Level);
    }
}
