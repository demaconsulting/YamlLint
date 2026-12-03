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
using DemaConsulting.YamlLint.Fixing;
using DemaConsulting.YamlLint.Linting;
using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Tests.TestSupport;

/// <summary>
///     Helpers for the tests of the fixes: settings that enable one rule, and checks that every fix has to pass.
/// </summary>
/// <remarks>
///     The helpers go through the public entry point <see cref="YamlFixer"/>, so a test that uses them checks the
///     rule, the engine, and the guard together; the checks of a fix that every test shares (the data is
///     unchanged, a second run changes nothing, the fixed text lints without the fixed problem) live here.
/// </remarks>
internal static class FixSupport
{
    /// <summary>
    ///     Creates settings in which only one rule is enabled, at level error.
    /// </summary>
    /// <param name="ruleId">The rule to enable.</param>
    /// <param name="options">The options of the rule.</param>
    /// <returns>The settings.</returns>
    public static YamlLintSettings Only(string ruleId, params (string Name, OptionValue Value)[] options) =>
        YamlLintSettings.Default
            .WithRules((_, _) => RuleSettings.Disable())
            .WithRule(ruleId, RuleSettings.Enable(RuleLevel.Error, options));

    /// <summary>
    ///     Fixes a text with settings in which only one rule is enabled and checks what every fix must satisfy. The
    ///     unsafe fixes are enabled when the rule is an unsafe rule, and then the data check allows exactly the
    ///     differences that the rule declares.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="ruleId">The rule to enable.</param>
    /// <param name="options">The options of the rule.</param>
    /// <returns>The fixed file, after the shared checks passed.</returns>
    public static FixedFile FixOnly(string text, string ruleId, params (string Name, OptionValue Value)[] options)
    {
        var settings = Only(ruleId, options);
        if (RuleCatalog.GetFixSafety(ruleId) == FixSafety.Safe)
        {
            return FixChecked(text, settings);
        }

        var rule = (IFixableRule)RuleCatalog.Create(ruleId, options.ToDictionary(o => o.Name, o => o.Value)).Rule!;
        return FixChecked(text, settings, rule.Relaxation, true);
    }

    /// <summary>
    ///     Fixes a text with settings in which only one rule is enabled, like <see cref="FixOnly"/>, with the unsafe
    ///     fixes enabled and a given difference in the data allowed.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="relaxation">The difference in the data that the rule declares.</param>
    /// <param name="ruleId">The rule to enable.</param>
    /// <param name="options">The options of the rule.</param>
    /// <returns>The fixed file, after the shared checks passed.</returns>
    public static FixedFile FixOnlyRelaxed(string text, DataRelaxation relaxation, string ruleId, params (string Name, OptionValue Value)[] options) =>
        FixChecked(text, Only(ruleId, options), relaxation, true);

    /// <summary>
    ///     Fixes a text and checks that the data is unchanged and that fixing again changes nothing.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="relaxation">The difference in the data that is allowed.</param>
    /// <param name="unsafeFixes">Whether the unsafe fixes are enabled.</param>
    /// <returns>The fixed file, after the shared checks passed.</returns>
    public static FixedFile FixChecked(string text, YamlLintSettings settings, DataRelaxation relaxation = DataRelaxation.None, bool unsafeFixes = false)
    {
        var options = new FixOptions { UnsafeFixes = unsafeFixes };
        var fixedFile = YamlFixer.FixText(text, "a.yaml", settings, options);

        // The loaded data is the same before and after, unless the text did not parse in the first place
        var before = DataSnapshot.TryRead(text);
        if (before is not null)
        {
            var after = DataSnapshot.TryRead(fixedFile.FixedText);
            Assert.NotNull(after);
            Assert.True(before.IsEquivalentTo(after, relaxation), "The fix changed the loaded data.");
        }

        // Fixing the fixed text again is a no-op
        var again = YamlFixer.FixText(fixedFile.FixedText, "a.yaml", settings, options);
        Assert.Equal(fixedFile.FixedText, again.FixedText);
        Assert.Empty(again.AppliedFixes);
        return fixedFile;
    }

    /// <summary>
    ///     Gets the problems of a text for the given settings.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="settings">The settings.</param>
    /// <returns>The problems.</returns>
    public static IReadOnlyList<LintProblem> Lint(string text, YamlLintSettings settings) =>
        YamlLinter.LintText(text, "a.yaml", settings).Problems;
}
