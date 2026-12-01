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
using DemaConsulting.YamlLint.Linting;
using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Linting;

/// <summary>
///     Unit tests for <see cref="DocumentLinter"/>.
/// </summary>
public class DocumentLinterTests
{
    /// <summary>
    ///     Creates settings that enable the given rules at error level with no options and nothing else.
    /// </summary>
    /// <param name="ruleIds">The rules to enable.</param>
    /// <returns>The settings.</returns>
    private static YamlLintSettings Enabling(params string[] ruleIds) =>
        ruleIds.Aggregate(new YamlLintSettings(), (settings, id) => settings.WithRule(id, RuleSettings.Enable()));

    /// <summary>
    ///     Lints a text with the given settings.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="ignorePath">The path that ignore patterns are matched against.</param>
    /// <returns>The problems.</returns>
    private static IReadOnlyList<LintProblem> Lint(string text, YamlLintSettings settings, string? ignorePath = "a.yaml") =>
        DocumentLinter.Lint(SourceDocument.Create(text), "a.yaml", ignorePath, DocumentLinter.Configure(settings));

    /// <summary>
    ///     Validates that settings with no enabled rule configure no rule.
    /// </summary>
    [Fact]
    public void DocumentLinter_Configure_NoRulesEnabled_ReturnsNoRules()
    {
        // Arrange: settings with every rule disabled
        var settings = new YamlLintSettings();

        // Act: configure
        var rules = DocumentLinter.Configure(settings);

        // Assert: no rule is configured
        Assert.Empty(rules);
    }

    /// <summary>
    ///     Validates that enabled rules are configured in catalog order with their level and ignore set.
    /// </summary>
    [Fact]
    public void DocumentLinter_Configure_EnabledRules_ReturnsRulesInCatalogOrderWithLevelAndIgnore()
    {
        // Arrange: two enabled rules, one at warning level with an ignore set
        var ignore = IgnorePatternSet.Parse("generated/");
        var settings = new YamlLintSettings()
            .WithRule("trailing-spaces", RuleSettings.Enable())
            .WithRule("line-length", RuleSettings.Enable(RuleLevel.Warning) with { Ignore = ignore });

        // Act: configure
        var rules = DocumentLinter.Configure(settings);

        // Assert: line-length comes first in catalog order and carries its level and ignore set
        Assert.Multiple(
            () => Assert.Equal(["line-length", "trailing-spaces"], rules.Select(r => r.Rule.Id)),
            () => Assert.Equal([RuleLevel.Warning, RuleLevel.Error], rules.Select(r => r.Level)),
            () => Assert.Same(ignore, rules[0].Ignore),
            () => Assert.Null(rules[1].Ignore));
    }

    /// <summary>
    ///     Validates that an enabled rule that is not implemented is accepted and not checked.
    /// </summary>
    [Fact]
    public void DocumentLinter_Configure_EnabledRuleNotImplemented_IsSkipped()
    {
        // Arrange: settings that enable a rule that this version does not check
        var settings = new YamlLintSettings().WithRule("anchors", RuleSettings.Enable());

        // Act: configure
        var rules = DocumentLinter.Configure(settings);

        // Assert: no rule is configured and no exception is thrown
        Assert.Empty(rules);
    }

    /// <summary>
    ///     Validates that invalid options of several rules are all listed in one exception.
    /// </summary>
    [Fact]
    public void DocumentLinter_Configure_InvalidOptions_ThrowsListingEveryProblem()
    {
        // Arrange: two rules with invalid options
        var settings = new YamlLintSettings()
            .WithRule("line-length", RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Text("long"))))
            .WithRule("empty-lines", RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Integer(-1))));

        // Act: configure
        var exception = Assert.Throws<ArgumentException>(() => DocumentLinter.Configure(settings));

        // Assert: the message names both rules and their options
        Assert.Multiple(
            () => Assert.Contains("rule \"line-length\", option \"max\"", exception.Message),
            () => Assert.Contains("rule \"empty-lines\", option \"max\"", exception.Message));
    }

    /// <summary>
    ///     Validates that a null argument is rejected.
    /// </summary>
    [Fact]
    public void DocumentLinter_Configure_NullSettings_ThrowsArgumentNullException()
    {
        // Arrange: no setup required

        // Act and assert: null settings are rejected
        Assert.Throws<ArgumentNullException>(() => DocumentLinter.Configure(null!));
    }

    /// <summary>
    ///     Validates that an enabled rule reports a problem with the file, position, level, rule, and message.
    /// </summary>
    [Fact]
    public void DocumentLinter_Lint_EnabledRule_ReportsProblemWithAllFields()
    {
        // Arrange: a line with a trailing space and a rule at warning level
        var settings = new YamlLintSettings().WithRule("trailing-spaces", RuleSettings.Enable(RuleLevel.Warning));
        var text = Yaml.Lines("a: 1" + Yaml.Spaces(1));

        // Act: lint
        var problems = Lint(text, settings);

        // Assert: the problem carries everything
        Assert.Equal([new LintProblem("a.yaml", 1, 5, RuleLevel.Warning, "trailing-spaces", "trailing spaces")], problems);
    }

    /// <summary>
    ///     Validates that a rule that is not enabled reports nothing.
    /// </summary>
    [Fact]
    public void DocumentLinter_Lint_RuleNotEnabled_ReportsNothing()
    {
        // Arrange: a line with a trailing space and only line-length enabled
        var text = Yaml.Lines("a: 1" + Yaml.Spaces(1));

        // Act: lint
        var problems = Lint(text, Enabling("line-length"));

        // Assert: nothing is reported
        Assert.Empty(problems);
    }

    /// <summary>
    ///     Validates that a syntax error is reported as the syntax pseudo-rule at error level even when no
    ///     rule is enabled.
    /// </summary>
    [Fact]
    public void DocumentLinter_Lint_SyntaxError_ReportedAlwaysAtErrorLevel()
    {
        // Arrange: invalid YAML and settings with no rule enabled
        var text = Yaml.Lines("a:", "  b: 1", " c: 2");

        // Act: lint
        var problems = Lint(text, new YamlLintSettings());

        // Assert: one problem for the pseudo-rule at the position of the error
        var problem = Assert.Single(problems);
        Assert.Multiple(
            () => Assert.Equal("syntax", problem.RuleId),
            () => Assert.Equal(RuleLevel.Error, problem.Level),
            () => Assert.Equal((3, 2), (problem.Line, problem.Column)),
            () => Assert.StartsWith("syntax error: ", problem.Message));
    }

    /// <summary>
    ///     Validates that the line-based rules still run on a document that has a syntax error.
    /// </summary>
    [Fact]
    public void DocumentLinter_Lint_SyntaxError_LineRulesStillRun()
    {
        // Arrange: invalid YAML (bad indentation on line 3) whose second line has a trailing space
        var text = Yaml.Lines("a:", "  b: 1" + Yaml.Spaces(1), " c: 2");

        // Act: lint
        var problems = Lint(text, Enabling("trailing-spaces"));

        // Assert: both the trailing space and the syntax error are reported
        Assert.Equal(["trailing-spaces", "syntax"], problems.Select(p => p.RuleId));
    }

    /// <summary>
    ///     Validates that directives and ignore patterns do not suppress a syntax problem.
    /// </summary>
    [Fact]
    public void DocumentLinter_Lint_SyntaxError_NotSuppressedByDirectivesOrRuleIgnore()
    {
        // Arrange: invalid YAML after a directive that disables everything, and a rule that ignores the file
        var text = Yaml.Lines("# yamllint disable", "a: [1,", "b: 2" + Yaml.Spaces(1));
        var ignore = IgnorePatternSet.Parse("a.yaml");
        var settings = new YamlLintSettings().WithRule("trailing-spaces", RuleSettings.Enable() with { Ignore = ignore });

        // Act: lint
        var problems = Lint(text, settings);

        // Assert: only the syntax problem remains
        Assert.Equal(["syntax"], problems.Select(p => p.RuleId));
    }

    /// <summary>
    ///     Validates that disable-file on the first line skips the whole file, including the syntax check.
    /// </summary>
    [Fact]
    public void DocumentLinter_Lint_DisableFile_ReportsNothing()
    {
        // Arrange: a disabled file with a syntax error and a trailing space
        var text = Yaml.Lines("# yamllint disable-file", "a: [1," + Yaml.Spaces(1));

        // Act: lint
        var problems = Lint(text, Enabling("trailing-spaces"));

        // Assert: nothing is reported
        Assert.Empty(problems);
    }

    /// <summary>
    ///     Validates that disable-line suppresses only the named rule on only that line.
    /// </summary>
    [Fact]
    public void DocumentLinter_Lint_DisableLineWithRule_SuppressesOnlyThatRuleOnThatLine()
    {
        // Arrange: two lines with trailing spaces, the first with a disable-line for another rule, the
        // second with a disable-line for the rule
        var text = Yaml.Lines(
            "a: 1  # yamllint disable-line rule:line-length" + Yaml.Spaces(1),
            "b: 2  # yamllint disable-line rule:trailing-spaces" + Yaml.Spaces(1),
            "c: 3" + Yaml.Spaces(1));

        // Act: lint with trailing-spaces enabled
        var problems = Lint(text, Enabling("trailing-spaces", "line-length"));

        // Assert: lines 1 (wrong rule named) and 3 are reported; line 2 is suppressed
        Assert.Equal([1, 3], problems.Select(p => p.Line));
    }

    /// <summary>
    ///     Validates that a rule ignores the files that its ignore patterns match and only those.
    /// </summary>
    [Theory]
    [InlineData("generated/a.yaml", 0)]
    [InlineData("src/a.yaml", 1)]
    [InlineData(null, 1)]
    public void DocumentLinter_Lint_RuleIgnore_SkipsRuleForMatchingPathsOnly(string? ignorePath, int expectedProblems)
    {
        // Arrange: a rule that ignores generated/ and a line with a trailing space
        var settings = new YamlLintSettings()
            .WithRule("trailing-spaces", RuleSettings.Enable() with { Ignore = IgnorePatternSet.Parse("generated/") });
        var text = Yaml.Lines("a: 1" + Yaml.Spaces(1));

        // Act: lint with the path to match
        var problems = Lint(text, settings, ignorePath);

        // Assert: the rule reports for paths that do not match, and always when the path is unknown
        Assert.Equal(expectedProblems, problems.Count);
    }

    /// <summary>
    ///     Validates that a rule ignore does not affect another rule.
    /// </summary>
    [Fact]
    public void DocumentLinter_Lint_RuleIgnore_DoesNotAffectOtherRules()
    {
        // Arrange: trailing-spaces ignores the file, line-length does not
        var settings = new YamlLintSettings()
            .WithRule("trailing-spaces", RuleSettings.Enable() with { Ignore = IgnorePatternSet.Parse("a.yaml") })
            .WithRule("line-length", RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Integer(3))));
        var text = Yaml.Lines("a: 1" + Yaml.Spaces(1));

        // Act: lint
        var problems = Lint(text, settings);

        // Assert: only the line-length problem is reported
        Assert.Equal(["line-length"], problems.Select(p => p.RuleId));
    }

    /// <summary>
    ///     Validates the ordering of problems by line, column, and rule identifier.
    /// </summary>
    [Fact]
    public void DocumentLinter_Lint_SeveralProblems_AreOrderedByLineColumnAndRule()
    {
        // Arrange: a first line with a trailing space after 80 characters, so that line-length and
        // trailing-spaces report at the same position, and a later line with a trailing space
        var long80 = "k: " + new string('x', 77);
        var text = Yaml.Lines(long80 + Yaml.Spaces(1), "b: 2", "c: 3" + Yaml.Spaces(1));
        var settings = Enabling("trailing-spaces", "line-length");

        // Act: lint
        var problems = Lint(text, settings);

        // Assert: line 1 comes first with line-length before trailing-spaces, then line 3
        Assert.Equal(
            [(1, 81, "line-length"), (1, 81, "trailing-spaces"), (3, 5, "trailing-spaces")],
            problems.Select(p => (p.Line, p.Column, p.RuleId)));
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void DocumentLinter_Lint_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: a valid document and rules
        var document = SourceDocument.Create("a: 1\n");
        var rules = DocumentLinter.Configure(new YamlLintSettings());

        // Act and assert: each null argument is rejected
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => DocumentLinter.Lint(null!, "a.yaml", null, rules)),
            () => Assert.Throws<ArgumentNullException>(() => DocumentLinter.Lint(document, null!, null, rules)),
            () => Assert.Throws<ArgumentNullException>(() => DocumentLinter.Lint(document, "a.yaml", null, null!)));
    }
}
