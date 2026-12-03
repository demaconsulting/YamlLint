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
///         keeps the data is found, and the others are refused and reported. The loop ends when no fix is left,
///         when a pass changes nothing, when a pass would produce a text that an earlier pass produced (which would
///         never end), or when <see cref="FixOptions.MaxPasses"/> passes were made.
///     </para>
///     <para>
///         A document that does not parse is never changed, because the data comparison needs the data. The unit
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

            var pass = RunPass(current, candidates, passes + 1);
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

        return new FixOutcome(current, passes, reachedLimit, applied, refused, analysis.Problems);
    }

    /// <summary>
    ///     Makes one pass: picks the fixes of the lowest phase that has a fix that survives, and applies them.
    /// </summary>
    /// <param name="current">The text before the pass.</param>
    /// <param name="candidates">The fixes that would change the text.</param>
    /// <param name="passNumber">The 1-based number of the pass.</param>
    /// <returns>The text after the pass, or <see langword="null"/> when no fix was applied, with the refused fixes.</returns>
    private static PassOutcome RunPass(string current, List<PlannedFix> candidates, int passNumber)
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
                Resolve(current, baseline, accepted, selected, refused);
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
    ///     Adds the fixes of a list to the accepted fixes as far as the data stays the same: all of them when
    ///     they keep it, otherwise the two halves one after the other, and a single fix that changes the data
    ///     is refused.
    /// </summary>
    /// <param name="current">The text before the pass.</param>
    /// <param name="baseline">The data of the text before the pass.</param>
    /// <param name="accepted">The fixes that keep the data so far; receives the fixes that are accepted.</param>
    /// <param name="pending">The fixes to try.</param>
    /// <param name="refused">Receives the fixes that change the data.</param>
    private static void Resolve(
        string current,
        DataSnapshot baseline,
        List<PlannedFix> accepted,
        List<PlannedFix> pending,
        List<RefusedFix> refused)
    {
        if (pending.Count == 0)
        {
            return;
        }

        // Try everything at once, which is what happens for almost every file
        var trial = accepted.Concat(pending).ToList();
        if (KeepsData(current, baseline, trial))
        {
            accepted.Clear();
            accepted.AddRange(trial);
            return;
        }

        if (pending.Count == 1)
        {
            var problem = pending[0].Problem;
            refused.Add(new RefusedFix(problem.RuleId, problem.Line, problem.Column, problem.Message, RefusalReason));
            return;
        }

        // Some fix changes the data: find it by halving
        var half = pending.Count / 2;
        Resolve(current, baseline, accepted, pending.GetRange(0, half), refused);
        Resolve(current, baseline, accepted, pending.GetRange(half, pending.Count - half), refused);
    }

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
    ///     The result of one pass.
    /// </summary>
    /// <param name="Text">The text after the pass, or <see langword="null"/> when no fix was applied.</param>
    /// <param name="Applied">The fixes that were applied.</param>
    /// <param name="Refused">The fixes that were refused.</param>
    private sealed record PassOutcome(string? Text, List<AppliedFix> Applied, List<RefusedFix> Refused);
}
