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
using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Linting;

/// <summary>
///     Checks one document with a set of configured rules and turns the findings into problems.
/// </summary>
/// <remarks>
///     <para>
///         The unit is the only consumer of the rule catalog. <see cref="Configure"/> creates the rules of
///         the enabled settings once, so that invalid options are reported before any file is read.
///         <see cref="Lint"/> then checks one document. A <c>disable-file</c> directive on the first line
///         ends the work: as in yamllint, the file is skipped, so it has no problems at all, a syntax
///         problem included. Otherwise it reports a YAML syntax error as the problem
///         <c>syntax</c> (always, at level error, and not suppressed by the other directives or by ignore
///         patterns), runs every configured rule on the document, the line-based rules on every line and the
///         token-based rules on the tokens that were read before the syntax error,
///         even when the document has a syntax error, drops the findings that the ignore patterns of a rule
///         or the directive comments suppress, drops the first rule finding at the position of the syntax
///         problem (as yamllint does, the syntax problem takes its place), and returns the problems ordered by
///         line, column, and rule identifier.
///     </para>
///     <para>
///         The unit is stateless and safe for concurrent use; the rules are immutable. It performs no I/O and
///         cannot be canceled.
///     </para>
/// </remarks>
internal static class DocumentLinter
{
    /// <summary>
    ///     The identifier of the pseudo-rule that reports YAML syntax errors.
    /// </summary>
    public const string SyntaxRuleId = "syntax";

    /// <summary>
    ///     Creates the rules that the settings enable.
    /// </summary>
    /// <param name="settings">The settings. Must not be <see langword="null"/>.</param>
    /// <returns>
    ///     One configured rule for each enabled rule, in the order of <see cref="RuleCatalog.RuleIds"/>.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when the options of an enabled rule are invalid; the message lists every problem of every
    ///     rule.
    /// </exception>
    public static IReadOnlyList<ConfiguredRule> Configure(YamlLintSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var rules = new List<ConfiguredRule>();
        var problems = new List<string>();
        foreach (var id in RuleCatalog.RuleIds)
        {
            var ruleSettings = settings.GetRule(id);
            if (!ruleSettings.Enabled)
            {
                continue;
            }

            // Creation reports every invalid option of the rule at once; every rule of the catalog is implemented, so
            // a creation without a rule always has problems
            var creation = RuleCatalog.Create(id, ruleSettings.Options);
            if (creation.Rule is null)
            {
                problems.AddRange(creation.Problems.Select(problem => Describe(id, problem)));
                continue;
            }

            rules.Add(new ConfiguredRule(creation.Rule, ruleSettings.Level, ruleSettings.Ignore));
        }

        if (problems.Count > 0)
        {
            throw new ArgumentException(
                "The settings contain invalid rule options: " + string.Join("; ", problems),
                nameof(settings));
        }

        return rules;
    }

    /// <summary>
    ///     Checks a document.
    /// </summary>
    /// <param name="document">The document to check. Must not be <see langword="null"/>.</param>
    /// <param name="displayPath">The path to report in the problems. Must not be <see langword="null"/>.</param>
    /// <param name="ignorePath">
    ///     The path of the file relative to the root of the settings, with <c>/</c> as separator, which the
    ///     ignore patterns of the rules are matched against; <see langword="null"/> when the file is outside
    ///     the root, so that no rule ignores it.
    /// </param>
    /// <param name="rules">The rules to run. Must not be <see langword="null"/>.</param>
    /// <returns>The problems ordered by line, then column, then rule identifier with ordinal comparison.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument other than <paramref name="ignorePath"/> is <see langword="null"/>.</exception>
    public static IReadOnlyList<LintProblem> Lint(
        SourceDocument document,
        string displayPath,
        string? ignorePath,
        IReadOnlyList<ConfiguredRule> rules) =>
        Analyze(document, displayPath, ignorePath, rules).Problems;

    /// <summary>
    ///     Checks a document and collects the fixes of the problems that have one.
    /// </summary>
    /// <param name="document">The document to check. Must not be <see langword="null"/>.</param>
    /// <param name="displayPath">The path to report in the problems. Must not be <see langword="null"/>.</param>
    /// <param name="ignorePath">
    ///     The path of the file relative to the root of the settings, with <c>/</c> as separator, which the
    ///     ignore patterns of the rules are matched against; <see langword="null"/> when the file is outside
    ///     the root, so that no rule ignores it.
    /// </param>
    /// <param name="rules">The rules to run. Must not be <see langword="null"/>.</param>
    /// <param name="unsafeFixes">
    ///     Whether the fixes of unsafe rules, and the unsafe fixes of safe rules, are collected. When
    ///     <see langword="false"/> (the default), the problems that only an unsafe fix could remove have
    ///     <see cref="LintProblem.UnsafeFixable"/> set and no fix.
    /// </param>
    /// <returns>
    ///     The problems, exactly as <see cref="Lint"/> returns them, with <see cref="LintProblem.Fixable"/> set
    ///     for the problems that have a fix that this run applies, and the fixes in the order of the rules. The
    ///     problems that their rule cannot fix and explains are listed in <see cref="DocumentAnalysis.Unfixed"/>
    ///     with the reason of the rule. A document with a syntax
    ///     problem has no fixes and no fixable problems, because the fixing engine does not change a document
    ///     that does not parse.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument other than <paramref name="ignorePath"/> is <see langword="null"/>.</exception>
    public static DocumentAnalysis Analyze(
        SourceDocument document,
        string displayPath,
        string? ignorePath,
        IReadOnlyList<ConfiguredRule> rules,
        bool unsafeFixes = false)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(displayPath);
        ArgumentNullException.ThrowIfNull(rules);

        // A disable-file directive skips the whole file, as in yamllint: nothing is reported, not even a
        // syntax error, which is what lets a template that is not valid YAML be excluded from the check
        var directives = DirectiveMap.Create(document);
        if (directives.FileDisabled)
        {
            return new DocumentAnalysis([], [], false);
        }

        var problems = new List<LintProblem>();
        var fixes = new List<PlannedFix>();

        // The syntax problem is not a rule: the rule directives and the ignore patterns do not apply to it
        (int Line, int Column)? syntaxPosition = null;
        if (SyntaxChecker.Check(document) is { } syntax)
        {
            problems.Add(new LintProblem(displayPath, syntax.Line, syntax.Column, RuleLevel.Error, SyntaxRuleId, syntax.Message));
            syntaxPosition = (syntax.Line, syntax.Column);
        }

        // The rules run on the lines and on the tokens that were read before the syntax error, whether or not
        // the text is well-formed YAML
        var context = FixContext.For(
            document,
            rules.Select(configured => configured.Rule).OfType<LineLengthRule>().FirstOrDefault()?.MaxLength ?? FixContext.Unlimited,
            rules.Select(configured => configured.Rule).OfType<EmptyLinesRule>().FirstOrDefault()?.MaxBlankLines ?? FixContext.Unlimited,
            unsafeFixes);
        var unfixed = new List<UnfixedProblem>();
        foreach (var configured in rules)
        {
            if (ignorePath is not null && configured.Ignore is { } ignore && ignore.IsIgnored(ignorePath))
            {
                continue;
            }

            var id = configured.Rule.Id;
            if (configured.Rule is IFixableRule fixable)
            {
                // A fixable rule reports its findings together with their fixes, so that a problem knows
                // whether it can be fixed; the fixes of an unsafe rule, and the unsafe fixes of a safe rule, are
                // used only when unsafe fixes are enabled
                foreach (var fix in fixable.Analyze(document, context).Where(f => !directives.IsDisabled(id, f.Finding.Line)))
                {
                    var applies = unsafeFixes || (fixable.Safety == FixSafety.Safe && fix.Safety == FixSafety.Safe);
                    var problem = new LintProblem(
                        displayPath,
                        fix.Finding.Line,
                        fix.Finding.Column,
                        configured.Level,
                        id,
                        fix.Finding.Message,
                        fix.IsFixable && applies,
                        fix.IsFixable && !applies);
                    problems.Add(problem);
                    if (problem.Fixable)
                    {
                        fixes.Add(new PlannedFix(fixable, fix, problem));
                    }
                    else if (!fix.IsFixable && fix.Reason is { } reason)
                    {
                        // The rule says why it leaves the problem, so that the run can tell the user
                        unfixed.Add(new UnfixedProblem(problem, reason));
                    }
                }

                continue;
            }

            problems.AddRange(configured.Rule.Check(document)
                .Where(finding => !directives.IsDisabled(id, finding.Line))
                .Select(finding => new LintProblem(displayPath, finding.Line, finding.Column, configured.Level, id, finding.Message)));
        }

        problems.Sort(Compare);

        // yamllint reports the syntax problem in place of the first rule finding at the same position, so the
        // syntax problem is not shown twice in the same spot; later findings there stay
        if (syntaxPosition is { } position)
        {
            var duplicate = problems.FindIndex(p =>
                p.RuleId != SyntaxRuleId && p.Line == position.Line && p.Column == position.Column);
            if (duplicate >= 0)
            {
                problems.RemoveAt(duplicate);
            }

            // The fixing engine leaves a document that does not parse alone
            return new DocumentAnalysis([.. problems.Select(p => p with { Fixable = false, UnsafeFixable = false })], [], true);
        }

        return new DocumentAnalysis(problems, fixes, false) { Unfixed = unfixed };
    }

    /// <summary>
    ///     Orders problems by line, column, rule identifier, and message.
    /// </summary>
    /// <param name="left">The first problem.</param>
    /// <param name="right">The second problem.</param>
    /// <returns>A negative number, zero, or a positive number, as <see cref="Comparison{T}"/> requires.</returns>
    private static int Compare(LintProblem left, LintProblem right)
    {
        var result = left.Line.CompareTo(right.Line);
        if (result != 0)
        {
            return result;
        }

        result = left.Column.CompareTo(right.Column);
        if (result != 0)
        {
            return result;
        }

        result = string.CompareOrdinal(left.RuleId, right.RuleId);
        return result != 0 ? result : string.CompareOrdinal(left.Message, right.Message);
    }

    /// <summary>
    ///     Describes an option problem of a rule for the exception message.
    /// </summary>
    /// <param name="ruleId">The rule name.</param>
    /// <param name="problem">The problem.</param>
    /// <returns>The description, naming the rule and, when there is one, the option.</returns>
    private static string Describe(string ruleId, RuleOptionProblem problem) =>
        problem.OptionName.Length == 0
            ? $"rule \"{ruleId}\": {problem.Message}"
            : $"rule \"{ruleId}\", option \"{problem.OptionName}\": {problem.Message}";
}
