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
        ruleIds.Aggregate(
            new YamlLintSettings(),
            (settings, id) => settings.WithRule(id, RuleSettings.Enable(RuleLevel.Error, SampleOptions.GetValueOrDefault(id, []))));

    /// <summary>
    ///     The options that a rule needs before it reports anything, because its defaults allow everything.
    /// </summary>
    private static readonly Dictionary<string, (string Name, OptionValue Value)[]> SampleOptions = new(StringComparer.Ordinal)
    {
        ["float-values"] = [("forbid-inf", OptionValue.Boolean(true))]
    };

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
        Assert.Equal([new LintProblem("a.yaml", 1, 5, RuleLevel.Warning, "trailing-spaces", "trailing spaces", Fixable: true)], problems);
    }

    /// <summary>
    ///     For each implemented rule, a text that violates it and the problem that is expected.
    /// </summary>
    private static readonly (string RuleId, string Text, int Line, int Column, string Message)[] Samples =
    [
        ("trailing-spaces", "a: 1 \n", 1, 5, "trailing spaces"),
        ("line-length", "a: " + new string('x', 40) + " " + new string('y', 40) + "\n", 1, 81, "line too long (84 > 80 characters)"),
        ("empty-lines", "a: 1\n\n\n\nb: 2\n", 4, 1, "too many blank lines (3 > 2)"),
        ("new-line-at-end-of-file", "a: 1", 1, 5, "no new line character at the end of file"),
        ("new-lines", "a: 1\r\n", 1, 5, "wrong new line character: expected \\n"),
        ("braces", "{ a: 1}\n", 1, 2, "too many spaces inside braces"),
        ("brackets", "[ a]\n", 1, 2, "too many spaces inside brackets"),
        ("colons", "a  : 1\n", 1, 3, "too many spaces before colon"),
        ("comments", "a: 1 # c\n", 1, 6, "too few spaces before comment: expected 2"),
        ("comments-indentation", "a: 1\n # c\n", 2, 2, "comment not indented like content"),
        ("commas", "[a,  b]\n", 1, 5, "too many spaces after comma"),
        ("hyphens", "-   a\n", 1, 4, "too many spaces after hyphen"),
        ("indentation", "a:\n  b:\n     c: 1\n", 3, 6, "wrong indentation: expected 4 but found 5"),
        ("document-start", "a: 1\n", 1, 1, "missing document start \"---\""),
        ("document-end", "---\na: 1\n", 2, 1, "missing document end \"...\""),
        ("truthy", "a: yes\n", 1, 4, "truthy value should be one of [false, true]"),
        ("octal-values", "a: 010\n", 1, 7, "forbidden implicit octal value \"010\""),
        ("float-values", "a: .inf\n", 1, 4, "forbidden infinite value \".inf\""),
        ("empty-values", "a:\n", 1, 3, "empty value in block mapping"),
        ("anchors", "- *a\n", 1, 3, "found undeclared alias \"a\""),
        ("key-duplicates", "a: 1\na: 2\n", 2, 1, "duplication of key \"a\" in mapping"),
        ("key-ordering", "b: 1\na: 2\n", 2, 1, "wrong ordering of key \"a\" in mapping"),
        ("quoted-strings", "a: b\n", 1, 4, "string value is not quoted with any quotes")
    ];

    /// <summary>
    ///     Gets, for each implemented rule, a text that violates it and the problem that is expected.
    /// </summary>
    /// <returns>Rows of rule, text, line, column, and message.</returns>
    public static TheoryData<string, string, int, int, string> RuleSamples()
    {
        var data = new TheoryData<string, string, int, int, string>();
        foreach (var (ruleId, text, line, column, message) in Samples)
        {
            data.Add(ruleId, text, line, column, message);
        }

        return data;
    }
    /// <summary>
    ///     Validates that every implemented rule is created, run, and reported with all fields of its
    ///     problem when it is enabled.
    /// </summary>
    [Theory]
    [MemberData(nameof(RuleSamples))]
    public void DocumentLinter_Lint_EachImplementedRule_ReportsProblemWithAllFields(
        string ruleId,
        string text,
        int line,
        int column,
        string message)
    {
        // Arrange: only the rule under test is enabled

        // Act: lint the sample that violates it
        var problems = Lint(text, Enabling(ruleId));

        // Assert: exactly one problem, of the rule that the text violates, with the level of the settings; the problem is
        // fixable when its rule has a fix for it (not for an undeclared alias or a forbidden infinite value), and
        // fixable only with the unsafe fixes when the rule is an unsafe rule
        var hasFix = RuleCatalog.GetFixability(ruleId) != RuleFixability.None
            && !message.Contains("undeclared", StringComparison.Ordinal)
            && !message.Contains("infinite", StringComparison.Ordinal)
            && !message.Contains("not a number", StringComparison.Ordinal);
        var isUnsafe = RuleCatalog.GetFixSafety(ruleId) == FixSafety.Unsafe;
        Assert.Equal(
            [new LintProblem("a.yaml", line, column, RuleLevel.Error, ruleId, message, Fixable: hasFix && !isUnsafe, UnsafeFixable: hasFix && isUnsafe)],
            problems);
    }

    /// <summary>
    ///     Validates that the samples cover every implemented rule, so that a new rule needs a sample.
    /// </summary>
    [Fact]
    public void DocumentLinter_Lint_RuleSamples_CoverEveryImplementedRule()
    {
        // Arrange: the rules with a sample

        // Act: read the identifiers of the samples
        var sampled = Samples.Select(sample => sample.RuleId).Order(StringComparer.Ordinal);

        // Assert: they are the implemented rules
        Assert.Equal([.. RuleCatalog.ImplementedRuleIds.Order(StringComparer.Ordinal)], sampled);
    }

    /// <summary>
    ///     Validates that a rule that is enabled together with all others is run with the others, in one pass.
    /// </summary>
    [Fact]
    public void DocumentLinter_Lint_AllImplementedRulesEnabled_EachReportsItsOwnProblem()
    {
        // Arrange: a text that breaks every implemented rule once
        var text = "a  : 1 \r\n" + "b: " + new string('x', 40) + " " + new string('y', 40) + "\r\n\r\n\r\n\r\nc: [x,  y]\r\nd:\r\n  -   z\r\ng: 1 #c\r\n # d\r\ne: { x: 1}\r\nf: [ y]\r\nn: yes\r\no: 010\r\np: .inf\r\nq:\r\nk:\r\n  l:\r\n     m: 1\r\nh: *q\r\na: 2";
        var settings = Enabling([.. RuleCatalog.ImplementedRuleIds]);

        // Act: lint
        var problems = Lint(text, settings);

        // Assert: the problems of all implemented rules are present
        Assert.Equal(
            [.. RuleCatalog.ImplementedRuleIds.Order(StringComparer.Ordinal)],
            problems.Select(p => p.RuleId).Distinct().Order(StringComparer.Ordinal));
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
    ///     Validates that the two texts of the bug report, which the YAML reader accepts and yamllint rejects (a tab
    ///     after a flow sequence, and a bare document after a document end marker), are reported as the syntax problem.
    /// </summary>
    [Theory]
    [InlineData("[ots]\t\n", 1, 6)]
    [InlineData("---\nscalar\n...\nkey: value\n", 4, 1)]
    public void DocumentLinter_Lint_TextThatYamllintRejects_ReportsTheSyntaxProblem(string text, int line, int column)
    {
        // Arrange: invalid YAML according to yamllint and settings with no rule enabled

        // Act: lint
        var problems = Lint(text, new YamlLintSettings());

        // Assert: one problem for the pseudo-rule at the position that yamllint reports
        var problem = Assert.Single(problems);
        Assert.Multiple(
            () => Assert.Equal("syntax", problem.RuleId),
            () => Assert.Equal(RuleLevel.Error, problem.Level),
            () => Assert.Equal((line, column), (problem.Line, problem.Column)),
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
    ///     Validates that a rule finding at the position of the syntax problem is dropped once, and a later
    ///     finding there stays.
    /// </summary>
    [Fact]
    public void DocumentLinter_Lint_FindingsAtSyntaxPosition_FirstIsDropped()
    {
        // Arrange: invalid YAML with its syntax problem at line 3, column 2, and two rules that each report
        // there, and a third that reports elsewhere
        var document = SourceDocument.Create(Yaml.Lines("a:", "  b: 1", " c: 2"));
        var rules = new[]
        {
            new ConfiguredRule(new FixedPositionRule("colons", (3, 2), (1, 1)), RuleLevel.Error, null),
            new ConfiguredRule(new FixedPositionRule("commas", (3, 2)), RuleLevel.Error, null)
        };

        // Act: lint
        var problems = DocumentLinter.Lint(document, "a.yaml", null, rules);

        // Assert: the first finding at the position of the syntax problem is gone, the other kept
        Assert.Equal(
            [("colons", 1, 1), ("commas", 3, 2), ("syntax", 3, 2)],
            problems.Select(p => (p.RuleId, p.Line, p.Column)));
    }

    /// <summary>
    ///     Validates that findings are not dropped when the text has no syntax problem or when they are not at
    ///     the position of the syntax problem.
    /// </summary>
    [Fact]
    public void DocumentLinter_Lint_FindingsAwayFromSyntaxPosition_AreKept()
    {
        // Arrange: valid YAML, and invalid YAML whose syntax problem is at another position
        var valid = SourceDocument.Create(Yaml.Lines("a:", "  b: 1", "c: 2"));
        var invalid = SourceDocument.Create(Yaml.Lines("a:", "  b: 1", " c: 2"));
        var rules = new[] { new ConfiguredRule(new FixedPositionRule("colons", (3, 2)), RuleLevel.Error, null) };
        var elsewhere = new[] { new ConfiguredRule(new FixedPositionRule("colons", (3, 3)), RuleLevel.Error, null) };

        // Act: lint both
        var withoutSyntaxProblem = DocumentLinter.Lint(valid, "a.yaml", null, rules);
        var otherPosition = DocumentLinter.Lint(invalid, "a.yaml", null, elsewhere);

        // Assert: the findings stay
        Assert.Multiple(
            () => Assert.Equal(["colons"], withoutSyntaxProblem.Select(p => p.RuleId)),
            () => Assert.Equal(["syntax", "colons"], otherPosition.Select(p => p.RuleId)));
    }

    /// <summary>
    ///     Validates that the rules that read tokens still run on a document that has a syntax error, on the
    ///     tokens that were read before it.
    /// </summary>
    [Fact]
    public void DocumentLinter_Lint_SyntaxError_TokenRulesStillRun()
    {
        // Arrange: a document without a start marker whose quoted scalar is never closed
        var text = Yaml.Lines("a: 1", "b: 'x");

        // Act: lint with the document start rule
        var problems = Lint(text, Enabling("document-start"));

        // Assert: the missing marker and the syntax error are both reported
        Assert.Equal(
            [("document-start", 1, 1), ("syntax", 2, 4)],
            problems.Select(p => (p.RuleId, p.Line, p.Column)));
    }

    /// <summary>
    ///     Validates that directives suppress the findings of the rules that read tokens.
    /// </summary>
    [Theory]
    [InlineData("# yamllint disable-line rule:document-start\na: 1\n")]
    [InlineData("# yamllint disable rule:document-start\na: 1\n")]
    [InlineData("a: 1  # yamllint disable-line rule:document-start\n")]
    public void DocumentLinter_Lint_DirectiveForTokenRule_SuppressesItsFinding(string text)
    {
        // Arrange: a document that lacks the start marker, with a directive for the rule

        // Act: lint with the document start rule
        var problems = Lint(text, Enabling("document-start"));

        // Assert: nothing is reported
        Assert.Empty(problems);
    }

    /// <summary>
    ///     A rule that reports at fixed positions, to test the engine independently of the real rules.
    /// </summary>
    private sealed class FixedPositionRule : ILintRule
    {
        /// <summary>
        ///     The positions to report.
        /// </summary>
        private readonly (int Line, int Column)[] _positions;

        /// <summary>
        ///     Initializes a new instance of the <see cref="FixedPositionRule"/> class.
        /// </summary>
        /// <param name="id">The identifier of the rule.</param>
        /// <param name="positions">The positions to report, as line and column.</param>
        public FixedPositionRule(string id, params (int Line, int Column)[] positions)
        {
            Id = id;
            _positions = positions;
        }

        /// <inheritdoc/>
        public string Id { get; }

        /// <inheritdoc/>
        public IEnumerable<RuleFinding> Check(SourceDocument document) =>
            _positions.Select(p => new RuleFinding(p.Line, p.Column, "reported"));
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

    /// <summary>
    ///     Analyzes a text with the given settings.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="ignorePath">The path that ignore patterns are matched against.</param>
    /// <returns>The analysis.</returns>
    private static DocumentAnalysis AnalyzeText(string text, YamlLintSettings settings, string? ignorePath = "a.yaml") =>
        DocumentLinter.Analyze(SourceDocument.Create(text), "a.yaml", ignorePath, DocumentLinter.Configure(settings));

    /// <summary>
    ///     Creates settings that enable the trailing-spaces rule and a braces rule that forbids flow mappings, which has no fix.
    /// </summary>
    /// <returns>The settings.</returns>
    private static YamlLintSettings TrailingSpacesAndForbiddenBraces() =>
        Enabling("trailing-spaces").WithRule("braces", RuleSettings.Enable(RuleLevel.Error, ("forbid", OptionValue.Boolean(true))));

    /// <summary>
    ///     Validates that the problems of an analysis are the problems that a lint reports.
    /// </summary>
    [Fact]
    public void DocumentLinter_Analyze_Problems_AreTheProblemsOfLint()
    {
        // Arrange: a document with problems of a fixable rule, of a rule without a fix, and of the syntax check, with the default rules
        const string text = "a: {b: 1}  \nc:   [1, 2\n";
        var rules = DocumentLinter.Configure(YamlLintSettings.Default);
        var document = SourceDocument.Create(text);

        // Act: lint and analyze
        var linted = DocumentLinter.Lint(document, "a.yaml", "a.yaml", rules);
        var analysis = DocumentLinter.Analyze(document, "a.yaml", "a.yaml", rules);

        // Assert: the same problems in the same order, and some are there
        Assert.Multiple(
            () => Assert.NotEmpty(linted),
            () => Assert.Equal(linted, analysis.Problems));
    }

    /// <summary>
    ///     Validates that a problem is fixable, and has a fix, exactly when its rule has a fix for it.
    /// </summary>
    [Fact]
    public void DocumentLinter_Analyze_FixableProblem_IsMarkedAndHasFix()
    {
        // Arrange: a line with a trailing space and a flow mapping that a rule forbids
        const string text = "a: {b: 1}  \n";

        // Act: analyze
        var analysis = AnalyzeText(text, TrailingSpacesAndForbiddenBraces());

        // Assert: the trailing space is fixable and has one fix, the forbidden mapping is not fixable and has none
        var fix = Assert.Single(analysis.Fixes);
        Assert.Multiple(
            () => Assert.Equal(["braces", "trailing-spaces"], analysis.Problems.Select(p => p.RuleId)),
            () => Assert.Equal([false, true], analysis.Problems.Select(p => p.Fixable)),
            () => Assert.Equal("trailing-spaces", fix.Rule.Id),
            () => Assert.Contains(fix.Problem, analysis.Problems),
            () => Assert.True(fix.Problem.Fixable),
            () => Assert.NotEmpty(fix.Fix.Edits),
            () => Assert.False(analysis.HasSyntaxError));
    }

    /// <summary>
    ///     Validates that a finding of a fixable rule that has no fix is not fixable and has no planned fix.
    /// </summary>
    [Fact]
    public void DocumentLinter_Analyze_FindingWithoutFix_IsNotFixableAndHasNoPlannedFix()
    {
        // Arrange: a flow mapping that the rule forbids, which cannot be fixed without rewriting it
        var text = Yaml.Lines("a: {b: 1}");
        var settings = new YamlLintSettings().WithRule("braces", RuleSettings.Enable(RuleLevel.Error, ("forbid", OptionValue.Boolean(true))));

        // Act: analyze
        var analysis = AnalyzeText(text, settings);

        // Assert: the problem is reported, marked as not fixable, and there is no fix
        var problem = Assert.Single(analysis.Problems);
        Assert.Multiple(
            () => Assert.Equal("braces", problem.RuleId),
            () => Assert.False(problem.Fixable),
            () => Assert.Empty(analysis.Fixes));
    }

    /// <summary>
    ///     Validates that a document with a syntax error has no fixes and no fixable problems, although its rules have problems with fixes.
    /// </summary>
    [Fact]
    public void DocumentLinter_Analyze_SyntaxError_HasNoFixesAndNoFixableProblems()
    {
        // Arrange: a document with a syntax error and a trailing space
        var text = Yaml.Lines("a: [1, 2" + Yaml.Spaces(1), "b: 3");

        // Act: analyze with a rule that would fix the space
        var analysis = AnalyzeText(text, Enabling("trailing-spaces"));

        // Assert: the syntax error and the space are reported, but nothing is fixable
        Assert.Multiple(
            () => Assert.True(analysis.HasSyntaxError),
            () => Assert.Empty(analysis.Fixes),
            () => Assert.Contains(analysis.Problems, problem => problem.RuleId == "syntax"),
            () => Assert.Contains(analysis.Problems, problem => problem.RuleId == "trailing-spaces"),
            () => Assert.All(analysis.Problems, problem => Assert.False(problem.Fixable)));
    }

    /// <summary>
    ///     Validates that a valid document does not report a syntax error.
    /// </summary>
    [Fact]
    public void DocumentLinter_Analyze_ValidDocument_HasNoSyntaxError()
    {
        // Arrange: a valid document
        // Act: analyze
        var analysis = AnalyzeText("a: 1\n", Enabling("trailing-spaces"));

        // Assert: no syntax error
        Assert.False(analysis.HasSyntaxError);
    }

    /// <summary>
    ///     Validates that a disable-file directive gives an empty analysis, a syntax error of the file included.
    /// </summary>
    [Fact]
    public void DocumentLinter_Analyze_DisableFile_GivesEmptyAnalysis()
    {
        // Arrange: a disabled file with a syntax error and a trailing space
        var text = Yaml.Lines("# yamllint disable-file", "a: [1, 2" + Yaml.Spaces(1));

        // Act: analyze
        var analysis = AnalyzeText(text, Enabling("trailing-spaces"));

        // Assert: no problem, no fix, and no syntax error
        Assert.Multiple(
            () => Assert.Empty(analysis.Problems),
            () => Assert.Empty(analysis.Fixes),
            () => Assert.False(analysis.HasSyntaxError));
    }

    /// <summary>
    ///     Validates that a finding that a directive disables gives neither a problem nor a fix.
    /// </summary>
    [Fact]
    public void DocumentLinter_Analyze_DirectiveDisabledFinding_GivesNoProblemAndNoFix()
    {
        // Arrange: a trailing space inside a disabled block and one after it
        var text = Yaml.Lines(
            "# yamllint disable rule:trailing-spaces",
            "a: 1" + Yaml.Spaces(1),
            "# yamllint enable rule:trailing-spaces",
            "b: 2" + Yaml.Spaces(1));

        // Act: analyze
        var analysis = AnalyzeText(text, Enabling("trailing-spaces"));

        // Assert: only the line after the block has a problem and a fix
        var problem = Assert.Single(analysis.Problems);
        var fix = Assert.Single(analysis.Fixes);
        Assert.Multiple(
            () => Assert.Equal(4, problem.Line),
            () => Assert.Equal(4, fix.Problem.Line),
            () => Assert.True(problem.Fixable));
    }

    /// <summary>
    ///     Validates that the ignore patterns of a rule remove its problems and its fixes for a path.
    /// </summary>
    /// <param name="ignorePath">The path that the ignore patterns are matched against.</param>
    /// <param name="expectedProblems">The number of problems that remain.</param>
    [Theory]
    [InlineData("generated/a.yaml", 0)]
    [InlineData("src/a.yaml", 1)]
    [InlineData(null, 1)]
    public void DocumentLinter_Analyze_RuleIgnorePattern_SkipsRuleAndItsFixes(string? ignorePath, int expectedProblems)
    {
        // Arrange: the trailing-spaces rule with an ignore pattern for the folder generated
        var settings = new YamlLintSettings()
            .WithRule("trailing-spaces", RuleSettings.Enable() with { Ignore = IgnorePatternSet.Parse("generated/") });

        // Act: analyze a line with a trailing space for the path
        var analysis = AnalyzeText(Yaml.Lines("a: 1" + Yaml.Spaces(1)), settings, ignorePath);

        // Assert: the problem and its fix are there unless the path is ignored; a file outside the root is never ignored
        Assert.Multiple(
            () => Assert.Equal(expectedProblems, analysis.Problems.Count),
            () => Assert.Equal(expectedProblems, analysis.Fixes.Count));
    }

    /// <summary>
    ///     Validates that the fixes come in the order of the rules, not in the order of the problems.
    /// </summary>
    [Fact]
    public void DocumentLinter_Analyze_Fixes_AreInRuleOrder()
    {
        // Arrange: a trailing space on the first line and extra spaces after a colon on the second line
        var text = Yaml.Lines("a: 1" + Yaml.Spaces(2), "b:" + Yaml.Spaces(3) + "2");

        // Act: analyze with both rules
        var analysis = AnalyzeText(text, Enabling("trailing-spaces", "colons"));

        // Assert: the problems are in line order and the fixes in the order of the rule catalog
        Assert.Multiple(
            () => Assert.Equal(["trailing-spaces", "colons"], analysis.Problems.Select(p => p.RuleId)),
            () => Assert.Equal(["colons", "trailing-spaces"], analysis.Fixes.Select(fix => fix.Rule.Id)));
    }

    /// <summary>
    ///     Validates that a document without a problem has an empty analysis.
    /// </summary>
    [Fact]
    public void DocumentLinter_Analyze_CleanDocument_HasNoProblemsAndNoFixes()
    {
        // Arrange: a clean document
        // Act: analyze
        var analysis = AnalyzeText("a: 1\n", TrailingSpacesAndForbiddenBraces());

        // Assert: nothing is found
        Assert.Multiple(
            () => Assert.Empty(analysis.Problems),
            () => Assert.Empty(analysis.Fixes),
            () => Assert.False(analysis.HasSyntaxError));
    }

    /// <summary>
    ///     Validates that null arguments of the analysis are rejected.
    /// </summary>
    [Fact]
    public void DocumentLinter_Analyze_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: a valid document and rules
        var document = SourceDocument.Create("a: 1\n");
        var rules = DocumentLinter.Configure(new YamlLintSettings());

        // Act and assert: each null argument is rejected
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => DocumentLinter.Analyze(null!, "a.yaml", null, rules)),
            () => Assert.Throws<ArgumentNullException>(() => DocumentLinter.Analyze(document, null!, null, rules)),
            () => Assert.Throws<ArgumentNullException>(() => DocumentLinter.Analyze(document, "a.yaml", null, null!)));
    }

    /// <summary>
    ///     Validates that an unsafe fix of a safe rule is planned only with unsafe fixes, and otherwise marks its
    ///     problem as one that unsafe fixes can remove.
    /// </summary>
    /// <param name="unsafeFixes">Whether the unsafe fixes are enabled.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DocumentLinter_Analyze_UnsafeFixOfSafeRule_IsPlannedOnlyWithUnsafeFixes(bool unsafeFixes)
    {
        // Arrange: a safe rule whose one fix is unsafe
        var rule = new FakeFixableRule(
            "restyle",
            FixPhase.Wrapping,
            DataRelaxation.None,
            (document, _) => [RuleFix.Of(new RuleFinding(1, 1, "restyle"), TextEdit.Insert(0, "# x\n")) with { Safety = FixSafety.Unsafe }]);

        // Act: analyze with and without unsafe fixes
        var analysis = DocumentLinter.Analyze(SourceDocument.Create("a: 1\n"), "a.yaml", "a.yaml", [FakeFixableRule.Configure(rule)], unsafeFixes);

        // Assert: the fix is planned with unsafe fixes; without them the problem says that unsafe fixes would fix it
        var problem = Assert.Single(analysis.Problems);
        Assert.Multiple(
            () => Assert.Equal(unsafeFixes, problem.Fixable),
            () => Assert.Equal(!unsafeFixes, problem.UnsafeFixable),
            () => Assert.Equal(unsafeFixes ? 1 : 0, analysis.Fixes.Count));
    }

    /// <summary>
    ///     Validates that a finding that its rule cannot fix and explains is listed with the reason, and that a
    ///     finding without a reason is not.
    /// </summary>
    [Fact]
    public void DocumentLinter_Analyze_FindingWithReason_IsListedAsUnfixed()
    {
        // Arrange: a rule that explains its findings and one that does not
        var rules = new[]
        {
            FakeFixableRule.Configure(FakeFixableRule.Reporting("explained", "x", "too hard")),
            FakeFixableRule.Configure(FakeFixableRule.Reporting("silent", "y"))
        };

        // Act: analyze a document with one finding of each
        var analysis = DocumentLinter.Analyze(SourceDocument.Create("a: x\nb: y\n"), "a.yaml", "a.yaml", rules);

        // Assert: both are problems; only the explained one is listed, with its reason and its problem
        var unfixed = Assert.Single(analysis.Unfixed);
        Assert.Multiple(
            () => Assert.Equal(2, analysis.Problems.Count),
            () => Assert.Equal("too hard", unfixed.Reason),
            () => Assert.Equal(("explained", 1, 4), (unfixed.Problem.RuleId, unfixed.Problem.Line, unfixed.Problem.Column)),
            () => Assert.False(unfixed.Problem.Fixable));
    }

    /// <summary>
    ///     Validates that the context that a fixable rule gets carries the limits of the line-length and empty-lines
    ///     rules and whether unsafe fixes are enabled.
    /// </summary>
    [Fact]
    public void DocumentLinter_Analyze_Context_CarriesTheLimitsAndUnsafeFixes()
    {
        // Arrange: line-length at 50, empty-lines at 3, and a rule that records its context
        FixContext? seen = null;
        var probe = new FakeFixableRule("probe", FixPhase.Layout, DataRelaxation.None, (_, context) =>
        {
            seen = context;
            return [];
        });
        var settings = new YamlLintSettings()
            .WithRule("line-length", RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Integer(50))))
            .WithRule("empty-lines", RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Integer(3))));
        var rules = DocumentLinter.Configure(settings).Append(FakeFixableRule.Configure(probe)).ToList();

        // Act: analyze with unsafe fixes
        DocumentLinter.Analyze(SourceDocument.Create("a: 1\n"), "a.yaml", "a.yaml", rules, true);

        // Assert: the context has the limits and the flag
        Assert.NotNull(seen);
        Assert.Equal((50, 3, true), (seen.MaxLineLength, seen.MaxEmptyLines, seen.UnsafeFixes));
    }
}
