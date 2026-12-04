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
using DemaConsulting.YamlLint.Linting;
using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Fixing;

/// <summary>
///     The fixing loop for one document: check, collect the fixes, apply them, verify that the data did not
///     change, and repeat until nothing more can be fixed.
/// </summary>
/// <remarks>
///     <para>
///         Each pass checks the text with <see cref="DocumentLinter.Analyze"/>, takes the fixes of the lowest
///         <see cref="FixPhase"/> that has any, keeps the ones whose edits do not overlap, applies them all at
///         once, and compares the data that the text loads to before and after (<see cref="DataSnapshot"/>). A
///         pass that changes the data is not applied as a whole: the fixes are split until the largest part that
///         keeps the data is found, and the others are refused and reported. The fixes of the last phase,
///         <see cref="FixPhase.Wrapping"/>, which nothing cleans up after, must also add no problem of any enabled
///         rule and must remove the problem they fix; a fix that does not is refused in the same way. A refused fix
///         that has a fallback (<see cref="RuleFix.Fallback"/>), a safe fix of the same problem, is replaced by it and
///         checked again in the same way, unless the fallback overlaps another fix of the pass. The loop ends when no fix is left,
///         when a pass changes nothing, when a pass would produce a text that an earlier pass produced (which would
///         never end), or when <see cref="FixOptions.MaxPasses"/> passes were made.
///     </para>
///     <para>
///         The problems that their rule cannot fix and explains are listed with the refused fixes, with the reason
///         of the rule, so that a user learns why a problem stays. A document that does not parse is never
///         changed, because the data comparison needs the data. The unit
///         is stateless, performs no I/O, and is safe for concurrent use.
///     </para>
/// </remarks>
internal static class DocumentFixer
{
    /// <summary>
    ///     The reason that the engine gives for a refused fix.
    /// </summary>
    private const string RefusalReason = "the fix would change the data that the file loads to";

    /// <summary>
    ///     The reason that the engine gives for a fix of the last phase that would add problems; the placeholder
    ///     is the list of the rules that would report them.
    /// </summary>
    private const string AddsProblemReason = "the fix would add a problem ({0})";

    /// <summary>
    ///     The reason that the engine gives for a fix of the last phase that would leave the problem it fixes.
    /// </summary>
    private const string KeepsProblemReason = "the fix would not remove the problem";

    /// <summary>
    ///     Fixes a document.
    /// </summary>
    /// <param name="displayPath">The path to report in the problems. Must not be <see langword="null"/>.</param>
    /// <param name="text">The text of the document, without a byte order mark. Must not be <see langword="null"/>.</param>
    /// <param name="ignorePath">The path that the ignore patterns of the rules are matched against, or <see langword="null"/>.</param>
    /// <param name="rules">The rules to run. Must not be <see langword="null"/>.</param>
    /// <param name="options">The options of the run. Must not be <see langword="null"/>.</param>
    /// <param name="cancellationToken">A token that cancels the run between passes.</param>
    /// <returns>The outcome: the fixed text, what was applied and refused, and the problems that remain.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument other than <paramref name="ignorePath"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is canceled.</exception>
    public static FixOutcome Fix(
        string displayPath,
        string text,
        string? ignorePath,
        IReadOnlyList<ConfiguredRule> rules,
        FixOptions options,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(displayPath);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(options);

        var current = text;
        var applied = new List<AppliedFix>();
        var refused = new List<RefusedFix>();
        var seen = new HashSet<string>(StringComparer.Ordinal) { current };
        var analysis = DocumentLinter.Analyze(SourceDocument.Create(current), displayPath, ignorePath, rules, options.UnsafeFixes);
        var passes = 0;
        var reachedLimit = false;
        var lint = new LintRun(displayPath, ignorePath, rules, options.UnsafeFixes);

        while (!analysis.HasSyntaxError)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // A fix that would not change the text is no progress and is not counted
            var candidates = analysis.Fixes
                .Where(planned => planned.Fix.Edits.Any(edit => !TextEditor.IsNoOp(current, edit)))
                .ToList();
            if (candidates.Count == 0)
            {
                refused.Clear();
                break;
            }

            if (passes >= options.MaxPasses)
            {
                reachedLimit = true;
                break;
            }

            var pass = RunPass(current, candidates, analysis.Problems, lint, passes + 1);
            refused = pass.Refused;

            // No fix survived, or the pass would repeat an earlier text: there is nothing more to gain
            if (pass.Text is null || !seen.Add(pass.Text))
            {
                break;
            }

            current = pass.Text;
            applied.AddRange(pass.Applied);
            passes++;
            analysis = DocumentLinter.Analyze(SourceDocument.Create(current), displayPath, ignorePath, rules, options.UnsafeFixes);
        }

        // The problems that their rule cannot fix are reported with the reason of the rule, at the positions of the
        // final text
        refused.AddRange(analysis.Unfixed.Select(entry => new RefusedFix(
            entry.Problem.RuleId, entry.Problem.Line, entry.Problem.Column, entry.Problem.Message, entry.Reason)));
        return new FixOutcome(current, passes, reachedLimit, applied, refused, analysis.Problems);
    }

    /// <summary>
    ///     Makes one pass: picks the fixes of the lowest phase that has a fix that survives, and applies them.
    /// </summary>
    /// <param name="current">The text before the pass.</param>
    /// <param name="candidates">The fixes that would change the text.</param>
    /// <param name="problems">The problems of the text before the pass.</param>
    /// <param name="lint">How the text is linted, for the check of the last phase.</param>
    /// <param name="passNumber">The 1-based number of the pass.</param>
    /// <returns>The text after the pass, or <see langword="null"/> when no fix was applied, with the refused fixes.</returns>
    private static PassOutcome RunPass(
        string current,
        List<PlannedFix> candidates,
        IReadOnlyList<LintProblem> problems,
        LintRun lint,
        int passNumber)
    {
        // The data that every fix has to keep; a text that was checked without a syntax error always parses
        var baseline = DataSnapshot.TryRead(current);
        var refused = new List<RefusedFix>();
        if (baseline is null)
        {
            return new PassOutcome(null, [], refused);
        }

        foreach (var phase in candidates.Select(planned => planned.Rule.Phase).Distinct().Order())
        {
            // Fixes that overlap an earlier fix wait for the next pass, unless nothing could be applied: the
            // fixes that were refused are out of the way then, so the ones that waited get their turn
            var pool = candidates.Where(planned => planned.Rule.Phase == phase).ToList();

            // Nothing runs after the last phase to clean up, so its fixes must also add no problem and must remove
            // the problem they fix
            var check = new PassCheck(current, baseline, phase == FixPhase.Wrapping ? lint : null, CountByRule(problems));
            while (pool.Count > 0)
            {
                var editor = new TextEditor();
                var selected = new List<PlannedFix>();
                var waiting = new List<PlannedFix>();
                foreach (var planned in pool)
                {
                    (editor.TryAdd(planned.Fix.Edits) ? selected : waiting).Add(planned);
                }

                var accepted = new List<PlannedFix>();
                Resolve(check, accepted, selected, refused, selected);
                if (accepted.Count > 0)
                {
                    var text = TextEditor.Apply(current, accepted.SelectMany(planned => planned.Fix.Edits));
                    var appliedFixes = accepted
                        .Select(planned => new AppliedFix(
                            planned.Rule.Id, planned.Problem.Line, planned.Problem.Column, planned.Problem.Message, passNumber))
                        .ToList();
                    return new PassOutcome(text, appliedFixes, refused);
                }

                pool = waiting;
            }
        }

        return new PassOutcome(null, [], refused);
    }

    /// <summary>
    ///     Adds the fixes of a list to the accepted fixes as far as the check of the pass allows: all of them when
    ///     they pass it, otherwise the two halves one after the other, and a single fix that fails it is refused, or
    ///     replaced by its fallback, which is checked in the same way.
    /// </summary>
    /// <param name="check">What the fixes of the pass must keep.</param>
    /// <param name="accepted">The fixes that pass the check so far; receives the fixes that are accepted.</param>
    /// <param name="pending">The fixes to try.</param>
    /// <param name="refused">Receives the fixes that fail the check, with the reason.</param>
    /// <param name="pass">All fixes that the pass tries, which a fallback must not overlap.</param>
    private static void Resolve(
        PassCheck check,
        List<PlannedFix> accepted,
        List<PlannedFix> pending,
        List<RefusedFix> refused,
        IReadOnlyList<PlannedFix> pass)
    {
        if (pending.Count == 0)
        {
            return;
        }

        // Try everything at once, which is what happens for almost every file
        var trial = accepted.Concat(pending).ToList();
        var failure = Failure(check, trial);
        if (failure is null)
        {
            accepted.Clear();
            accepted.AddRange(trial);
            return;
        }

        if (pending.Count == 1)
        {
            // A refused fix with a fallback, a safe fix of the same problem, gets the fallback in its place; the
            // fallback has no fallback, so it is refused with its own reason when it fails too
            var single = pending[0];
            if (single.Fix.Fallback.Count > 0 && FallbackFits(single, pass))
            {
                var fallback = single with { Fix = new RuleFix(single.Fix.Finding, single.Fix.Fallback) };
                Resolve(check, accepted, [fallback], refused, pass);
                return;
            }

            var problem = single.Problem;
            refused.Add(new RefusedFix(problem.RuleId, problem.Line, problem.Column, problem.Message, failure));
            return;
        }

        // Some fix fails the check: find it by halving
        var half = pending.Count / 2;
        Resolve(check, accepted, pending.GetRange(0, half), refused, pass);
        Resolve(check, accepted, pending.GetRange(half, pending.Count - half), refused, pass);
    }

    /// <summary>
    ///     Determines whether the fallback of a fix overlaps no edit of the other fixes of the pass.
    /// </summary>
    /// <param name="planned">The fix whose fallback is tried.</param>
    /// <param name="pass">All fixes that the pass tries.</param>
    /// <returns><see langword="true"/> when the fallback can be applied together with any of the other fixes.</returns>
    private static bool FallbackFits(PlannedFix planned, IReadOnlyList<PlannedFix> pass)
    {
        var editor = new TextEditor();
        foreach (var other in pass.Where(other => !ReferenceEquals(other, planned)))
        {
            editor.TryAdd(other.Fix.Edits);
        }

        return editor.TryAdd(planned.Fix.Fallback);
    }

    /// <summary>
    ///     Checks a set of fixes that would be applied together.
    /// </summary>
    /// <param name="check">What the fixes of the pass must keep.</param>
    /// <param name="fixes">The fixes to apply together.</param>
    /// <returns>The reason to refuse the set, or <see langword="null"/> when it passes the check.</returns>
    private static string? Failure(PassCheck check, List<PlannedFix> fixes)
    {
        // The data comes first: a fix that changes it is never applied
        if (!KeepsData(check.Current, check.Baseline, fixes))
        {
            return RefusalReason;
        }

        if (check.Lint is not { } lint)
        {
            return null;
        }

        // The fixes of the last phase must add no problem of another rule, and each must remove its own problem
        var trial = TextEditor.Apply(check.Current, fixes.SelectMany(planned => planned.Fix.Edits));
        var after = CountByRule(DocumentLinter.Analyze(
            SourceDocument.Create(trial), lint.DisplayPath, lint.IgnorePath, lint.Rules, lint.UnsafeFixes).Problems);
        var fixedByRule = fixes.GroupBy(planned => planned.Rule.Id).ToDictionary(group => group.Key, group => group.Count());
        var added = after
            .Where(entry => !fixedByRule.ContainsKey(entry.Key) && entry.Value > check.Before.GetValueOrDefault(entry.Key))
            .Select(entry => entry.Key)
            .Order(StringComparer.Ordinal)
            .ToList();
        if (added.Count > 0)
        {
            return string.Format(CultureInfo.InvariantCulture, AddsProblemReason, string.Join(", ", added));
        }

        return fixedByRule.Any(entry => after.GetValueOrDefault(entry.Key) > check.Before.GetValueOrDefault(entry.Key) - entry.Value)
            ? KeepsProblemReason
            : null;
    }

    /// <summary>
    ///     Counts problems by the rule that reports them.
    /// </summary>
    /// <param name="problems">The problems.</param>
    /// <returns>The number of problems of each rule that reports any.</returns>
    private static Dictionary<string, int> CountByRule(IReadOnlyList<LintProblem> problems) =>
        problems.GroupBy(problem => problem.RuleId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

    /// <summary>
    ///     Determines whether applying a set of fixes leaves the loaded data unchanged.
    /// </summary>
    /// <param name="current">The text before the pass.</param>
    /// <param name="baseline">The data of the text before the pass.</param>
    /// <param name="fixes">The fixes to apply together.</param>
    /// <returns><see langword="true"/> when the result parses and loads to the same data.</returns>
    private static bool KeepsData(string current, DataSnapshot baseline, List<PlannedFix> fixes)
    {
        // An unsafe rule may declare differences that a loader does not notice, but only for its own fixes: the fixes
        // of every distinct declaration are checked on their own against exactly that declaration, so that the
        // relaxation of one rule never lets the fix of another rule change the data. A safe rule has no relaxation
        var groups = fixes.GroupBy(Declared).ToList();
        if (groups.Count > 1 && groups.Any(group => !KeepsData(current, baseline, [.. group], group.Key)))
        {
            return false;
        }

        // All fixes together must still load; the declarations that were checked above are all that is allowed
        var combined = groups.Aggregate(DataRelaxation.None, (all, group) => all | group.Key);
        return KeepsData(current, baseline, fixes, combined);
    }

    /// <summary>
    ///     Determines whether applying a set of fixes leaves the loaded data unchanged apart from a relaxation.
    /// </summary>
    /// <param name="current">The text before the pass.</param>
    /// <param name="baseline">The data of the text before the pass.</param>
    /// <param name="fixes">The fixes to apply together.</param>
    /// <param name="relaxation">The differences that are allowed.</param>
    /// <returns><see langword="true"/> when the result parses and loads to the same data.</returns>
    private static bool KeepsData(string current, DataSnapshot baseline, List<PlannedFix> fixes, DataRelaxation relaxation)
    {
        var after = DataSnapshot.TryRead(TextEditor.Apply(current, fixes.SelectMany(planned => planned.Fix.Edits)));
        return after is not null && baseline.IsEquivalentTo(after, relaxation);
    }

    /// <summary>
    ///     Gets the data relaxation that applies to a planned fix: none for a safe rule, whatever it declares.
    /// </summary>
    /// <param name="planned">The planned fix.</param>
    /// <returns>The relaxation to check the fix against.</returns>
    private static DataRelaxation Declared(PlannedFix planned) =>
        planned.Rule.Safety == FixSafety.Safe ? DataRelaxation.None : planned.Rule.Relaxation;

    /// <summary>
    ///     How the fixing loop lints a text, so that a pass can lint the text that a set of fixes would produce.
    /// </summary>
    /// <param name="DisplayPath">The path to report in the problems.</param>
    /// <param name="IgnorePath">The path that the ignore patterns of the rules are matched against, or <see langword="null"/>.</param>
    /// <param name="Rules">The rules to run.</param>
    /// <param name="UnsafeFixes">Whether the unsafe fixes are enabled.</param>
    private sealed record LintRun(string DisplayPath, string? IgnorePath, IReadOnlyList<ConfiguredRule> Rules, bool UnsafeFixes);

    /// <summary>
    ///     What the fixes of one phase of a pass must keep.
    /// </summary>
    /// <param name="Current">The text before the pass.</param>
    /// <param name="Baseline">The data of the text before the pass.</param>
    /// <param name="Lint">How to lint the result, for the last phase; <see langword="null"/> when only the data is checked.</param>
    /// <param name="Before">The number of problems of each rule in the text before the pass.</param>
    private sealed record PassCheck(string Current, DataSnapshot Baseline, LintRun? Lint, Dictionary<string, int> Before);

    /// <summary>
    ///     The result of one pass.
    /// </summary>
    /// <param name="Text">The text after the pass, or <see langword="null"/> when no fix was applied.</param>
    /// <param name="Applied">The fixes that were applied.</param>
    /// <param name="Refused">The fixes that were refused.</param>
    private sealed record PassOutcome(string? Text, List<AppliedFix> Applied, List<RefusedFix> Refused);
}
