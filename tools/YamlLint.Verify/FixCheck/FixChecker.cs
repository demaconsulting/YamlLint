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
using DemaConsulting.YamlLint.Verify.Checks;
using DemaConsulting.YamlLint.Verify.Python;
using DemaConsulting.YamlLint.Verify.Verification;

namespace DemaConsulting.YamlLint.Verify.FixCheck;

/// <summary>
///     Fixes one text and checks the properties the fix must have.
/// </summary>
/// <remarks>
///     <para>
///         For a valid file the fix must (1) not change the loaded data, as the YamlDotNet event model
///         (<see cref="YamlDataModel"/>) sees it, (2) not change the data that PyYAML loads, (3) keep every word of
///         the comments (<see cref="CommentWords"/>), (4) be stable: fixing the fixed text changes nothing, and
///         (5) leave no lint problem. A fix that the fixer refuses is a finding too: the policy is that everything
///         but invalid YAML is fixed.
///     </para>
///     <para>
///         A file that is invalid YAML is only fixed to see that the fixer does not crash on it. The checks do
///         not stop at the first failure: every property is reported. The checker holds no state of its own.
///     </para>
/// </remarks>
internal sealed class FixChecker
{
    /// <summary>
    ///     The most lint problems reported per file after the fix.
    /// </summary>
    private const int MaxLintFindings = 20;

    /// <summary>
    ///     The fixer, reached through its adapter.
    /// </summary>
    private readonly IYamlFixAdapter _fixer;

    /// <summary>
    ///     The independent PyYAML loader.
    /// </summary>
    private readonly IPyYamlLoader _pyYaml;

    /// <summary>
    ///     The time limit for one call of PyYAML.
    /// </summary>
    private readonly TimeSpan _pythonTimeout;

    /// <summary>
    ///     Initializes a new instance of the <see cref="FixChecker"/> class.
    /// </summary>
    /// <param name="fixer">The adapter of the fixer. Must not be null.</param>
    /// <param name="pyYaml">The PyYAML loader. Must not be null.</param>
    /// <param name="pythonTimeout">The time limit for one call of PyYAML; must be positive.</param>
    public FixChecker(IYamlFixAdapter fixer, IPyYamlLoader pyYaml, TimeSpan pythonTimeout)
    {
        ArgumentNullException.ThrowIfNull(fixer);
        ArgumentNullException.ThrowIfNull(pyYaml);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(pythonTimeout, TimeSpan.Zero);
        _fixer = fixer;
        _pyYaml = pyYaml;
        _pythonTimeout = pythonTimeout;
    }

    /// <summary>
    ///     Fixes a text and checks the fix.
    /// </summary>
    /// <param name="path">The full path of the file, for the findings. Must not be null.</param>
    /// <param name="text">The text of the file, without a byte order mark. Must not be null.</param>
    /// <param name="config">The configuration. Must not be null.</param>
    /// <returns>The result with every finding.</returns>
    public async Task<PairResult> CheckAsync(string path, string text, ConfigChoice config)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(config);
        var findings = new List<Finding>();

        // Is the file valid YAML at all? The library and the YamlDotNet parser must agree
        var original = YamlDataModel.Load(text);
        var syntaxOnOriginal = YamlLinter.LintText(text, path, config.Settings).Problems.FirstOrDefault(static p => p.RuleId == LintDiffChecker.SyntaxRule);
        var invalid = !original.Loaded || syntaxOnOriginal is not null;

        FixAttempt attempt;
        try
        {
            attempt = _fixer.Fix(text, path, config.Settings);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            findings.Add(new Finding(path, config.Name, FindingKind.FixCrash, string.Empty, 0, 0, $"{ex.GetType().Name}: {ex.Message}"));
            return PairResult.Of(path, config.Name, PairBucket.Incomplete, findings);
        }

        if (invalid)
        {
            // Invalid YAML is unfixable by definition: the fixer only has to survive it
            return PairResult.Of(path, config.Name, PairBucket.SyntaxError, findings);
        }

        if (attempt.RefusedReason is not null)
        {
            findings.Add(new Finding(path, config.Name, FindingKind.FixRefused, string.Empty, 0, 0, attempt.RefusedReason));
            return PairResult.Of(path, config.Name, PairBucket.Normal, findings);
        }

        var fixedText = attempt.Text;
        CheckModel(path, config.Name, original, fixedText, findings);
        if (!_fixer.UnsafeFixes)
        {
            // A safe fix must keep the data under the core schema of YAML 1.2 as well; the unsafe fixes declare that
            // they may change it, so only the YAML 1.1 checks apply to them
            CheckModelYaml12(path, config.Name, text, fixedText, findings);
        }

        await CheckPyYamlAsync(path, config.Name, text, fixedText, findings);
        CheckComments(path, config.Name, text, fixedText, findings);
        CheckStable(path, config, fixedText, findings);
        CheckLintClean(path, config, fixedText, findings);
        return PairResult.Of(path, config.Name, PairBucket.Normal, findings);
    }

    /// <summary>
    ///     Describes where two texts first differ.
    /// </summary>
    /// <param name="before">The first text. Must not be null.</param>
    /// <param name="after">The second text. Must not be null.</param>
    /// <returns>The first differing line of each text, shortened, with its 1-based number.</returns>
    internal static string DescribeDifference(string before, string after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        var left = before.Split('\n');
        var right = after.Split('\n');
        var count = Math.Min(left.Length, right.Length);
        for (var i = 0; i < count; i++)
        {
            if (!string.Equals(left[i], right[i], StringComparison.Ordinal))
            {
                return $"line {i + 1}: \"{Shorten(left[i])}\" became \"{Shorten(right[i])}\"";
            }
        }

        return left.Length == right.Length
            ? "the texts are equal"
            : $"the text has {left.Length} lines and then {right.Length} lines";
    }

    /// <summary>
    ///     Checks that the YamlDotNet model of the data is unchanged.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="config">The configuration name.</param>
    /// <param name="original">The model of the original text.</param>
    /// <param name="fixedText">The fixed text.</param>
    /// <param name="findings">Receives the findings.</param>
    private static void CheckModel(string path, string config, ModelLoad original, string fixedText, List<Finding> findings)
    {
        var fixedModel = YamlDataModel.Load(fixedText);
        if (!fixedModel.Loaded)
        {
            findings.Add(new Finding(path, config, FindingKind.DataChanged, string.Empty, 0, 0, $"the fixed text is no longer valid YAML: {fixedModel.Error}"));
        }
        else if (!string.Equals(original.Canonical, fixedModel.Canonical, StringComparison.Ordinal))
        {
            findings.Add(new Finding(path, config, FindingKind.DataChanged, string.Empty, 0, 0, $"the data differs: {DescribeDifference(original.Canonical!, fixedModel.Canonical!)}"));
        }
    }

    /// <summary>
    ///     Checks that the data of the YamlDotNet model under the core schema of YAML 1.2 is unchanged.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="config">The configuration name.</param>
    /// <param name="text">The original text.</param>
    /// <param name="fixedText">The fixed text.</param>
    /// <param name="findings">Receives the findings.</param>
    private static void CheckModelYaml12(string path, string config, string text, string fixedText, List<Finding> findings)
    {
        var before = YamlDataModel.Load(text, yaml12: true);
        var after = YamlDataModel.Load(fixedText, yaml12: true);
        if (!before.Loaded || !after.Loaded)
        {
            return;
        }

        if (!string.Equals(before.Canonical, after.Canonical, StringComparison.Ordinal))
        {
            findings.Add(new Finding(path, config, FindingKind.DataChanged, string.Empty, 0, 0, $"the data differs under YAML 1.2: {DescribeDifference(before.Canonical!, after.Canonical!)}"));
        }
    }

    /// <summary>
    ///     Checks that the data that PyYAML loads is unchanged.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="config">The configuration name.</param>
    /// <param name="text">The original text.</param>
    /// <param name="fixedText">The fixed text.</param>
    /// <param name="findings">Receives the findings.</param>
    private async Task CheckPyYamlAsync(string path, string config, string text, string fixedText, List<Finding> findings)
    {
        IReadOnlyList<PyYamlLoad> loads;
        try
        {
            loads = await _pyYaml.LoadAsync([text, fixedText], _pythonTimeout);
        }
        catch (TimeoutException ex)
        {
            findings.Add(new Finding(path, config, FindingKind.Timeout, string.Empty, 0, 0, ex.Message));
            return;
        }
        catch (InvalidOperationException ex)
        {
            findings.Add(new Finding(path, config, FindingKind.TheirsCrash, string.Empty, 0, 0, ex.Message));
            return;
        }

        if (!loads[0].Loaded)
        {
            // PyYAML cannot load the original (for example a key that is a sequence), so there is nothing to compare
            findings.Add(new Finding(path, config, FindingKind.PyYamlSkipped, string.Empty, 0, 0, loads[0].Error ?? "not loadable"));
        }
        else if (!loads[1].Loaded)
        {
            findings.Add(new Finding(path, config, FindingKind.PyYamlDataChanged, string.Empty, 0, 0, $"PyYAML cannot load the fixed text: {loads[1].Error}"));
        }
        else if (!string.Equals(loads[0].Data, loads[1].Data, StringComparison.Ordinal))
        {
            findings.Add(new Finding(path, config, FindingKind.PyYamlDataChanged, string.Empty, 0, 0, $"the data differs: {DescribeDifference(loads[0].Data!, loads[1].Data!)}"));
        }
    }

    /// <summary>
    ///     Checks that the words of the comments are unchanged.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="config">The configuration name.</param>
    /// <param name="text">The original text.</param>
    /// <param name="fixedText">The fixed text.</param>
    /// <param name="findings">Receives the findings.</param>
    private static void CheckComments(string path, string config, string text, string fixedText, List<Finding> findings)
    {
        var before = CommentWords.Of(text);
        var after = CommentWords.Of(fixedText);
        if (before is null || after is null)
        {
            return;
        }

        var difference = CommentWords.Difference(before, after);
        if (difference is not null)
        {
            findings.Add(new Finding(path, config, FindingKind.CommentsChanged, string.Empty, 0, 0, difference));
        }
    }

    /// <summary>
    ///     Checks that fixing the fixed text changes nothing.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="config">The configuration.</param>
    /// <param name="fixedText">The fixed text.</param>
    /// <param name="findings">Receives the findings.</param>
    private void CheckStable(string path, ConfigChoice config, string fixedText, List<Finding> findings)
    {
        try
        {
            var second = _fixer.Fix(fixedText, path, config.Settings);
            if (second.RefusedReason is not null)
            {
                findings.Add(new Finding(path, config.Name, FindingKind.NotIdempotent, string.Empty, 0, 0, $"the second fix refused: {second.RefusedReason}"));
            }
            else if (!string.Equals(second.Text, fixedText, StringComparison.Ordinal))
            {
                findings.Add(new Finding(path, config.Name, FindingKind.NotIdempotent, string.Empty, 0, 0, $"the second fix changed the text: {DescribeDifference(fixedText, second.Text)}"));
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            findings.Add(new Finding(path, config.Name, FindingKind.FixCrash, string.Empty, 0, 0, $"the second fix threw {ex.GetType().Name}: {ex.Message}"));
        }
    }

    /// <summary>
    ///     Checks that the fixed text has no lint problem.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="config">The configuration.</param>
    /// <param name="fixedText">The fixed text.</param>
    /// <param name="findings">Receives the findings.</param>
    private void CheckLintClean(string path, ConfigChoice config, string fixedText, List<Finding> findings)
    {
        var problems = YamlLinter.LintText(fixedText, path, config.Settings).Problems;
        foreach (var problem in problems.Take(MaxLintFindings))
        {
            // The problem of a rule that is report-only, or unsafe while the unsafe fixes are off, is expected to remain
            var byDesign = RuleCatalog.GetFixability(problem.RuleId) == RuleFixability.None
                || (!_fixer.UnsafeFixes && RuleCatalog.GetFixSafety(problem.RuleId) == FixSafety.Unsafe);
            findings.Add(new Finding(
                path,
                config.Name,
                byDesign && problem.RuleId != LintDiffChecker.SyntaxRule ? FindingKind.NotFixedByDesign : FindingKind.NotLintClean,
                problem.RuleId,
                problem.Line,
                problem.Column,
                $"[{problem.Level.ToString().ToLowerInvariant()}] {problem.Message}"));
        }
    }

    /// <summary>
    ///     Shortens a line for a message.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <returns>The line without a trailing carriage return, at most 100 characters.</returns>
    private static string Shorten(string line)
    {
        var trimmed = line.TrimEnd('\r');
        return trimmed.Length <= 100 ? trimmed : trimmed[..100] + "...";
    }
}
