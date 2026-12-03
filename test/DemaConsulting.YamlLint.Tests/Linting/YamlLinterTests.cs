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
///     Unit tests for <see cref="YamlLinter.LintText"/>, which also exercise the line rules and the token rules
///     end to end through the engine.
/// </summary>
public class YamlLinterTests
{
    /// <summary>
    ///     Lints a text with the default settings.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The problems.</returns>
    private static IReadOnlyList<LintProblem> LintDefault(string text) =>
        YamlLinter.LintText(text, "a.yaml", TestSettings.LineRules).Problems;

    /// <summary>
    ///     Reduces problems to line, column, and rule for compact assertions.
    /// </summary>
    /// <param name="problems">The problems.</param>
    /// <returns>Tuples of line, column, and rule identifier.</returns>
    private static IEnumerable<(int Line, int Column, string Rule)> Summary(IEnumerable<LintProblem> problems) =>
        problems.Select(p => (p.Line, p.Column, p.RuleId));

    /// <summary>
    ///     Validates that a clean document has no problems and counts as one checked file.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_CleanDocument_HasNoProblems()
    {
        // Arrange: a document that complies with the default rules
        var text = Yaml.Lines("---", "name: demo", "items:", "  - a", "  - b");

        // Act: lint with the default settings
        var result = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default);

        // Assert: nothing is reported and one file was checked
        Assert.Multiple(
            () => Assert.Empty(result.Problems),
            () => Assert.Empty(result.Failures),
            () => Assert.Equal(1, result.FilesChecked),
            () => Assert.Equal(0, result.ErrorCount),
            () => Assert.Equal(0, result.WarningCount));
    }

    /// <summary>
    ///     Validates that the trailing-spaces rule reports through the engine with its message and position.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_TrailingSpaces_ReportsProblem()
    {
        // Arrange: a line that ends with two spaces
        var text = Yaml.Lines("a: 1", "b: 2" + Yaml.Spaces(2));

        // Act: lint
        var problems = LintDefault(text);

        // Assert: the problem is reported after the last character of line 2
        Assert.Equal([new LintProblem("a.yaml", 2, 5, RuleLevel.Error, "trailing-spaces", "trailing spaces", Fixable: true)], problems);
    }

    /// <summary>
    ///     Validates that the line-length rule reports through the engine with its message and position.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_LineTooLong_ReportsProblem()
    {
        // Arrange: a line of 81 characters with a space inside, so that it cannot be a single word
        var text = Yaml.Lines("a: " + new string('x', 38) + " " + new string('y', 39));

        // Act: lint
        var problems = LintDefault(text);

        // Assert: the problem is reported at the first character over the limit
        Assert.Equal(
            [new LintProblem("a.yaml", 1, 81, RuleLevel.Error, "line-length", "line too long (81 > 80 characters)", Fixable: true)],
            problems);
    }

    /// <summary>
    ///     Validates that the new-line-at-end-of-file rule reports through the engine.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_NoFinalNewline_ReportsProblem()
    {
        // Arrange: a document whose last line has no terminator
        var text = Yaml.LinesWithoutFinalNewline("a: 1", "b: 2");

        // Act: lint
        var problems = LintDefault(text);

        // Assert: the problem is reported after the last character
        Assert.Equal(
            [new LintProblem("a.yaml", 2, 5, RuleLevel.Error, "new-line-at-end-of-file", "no new line character at the end of file", Fixable: true)],
            problems);
    }

    /// <summary>
    ///     Validates that the new-lines rule reports through the engine.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_CrlfLineEndings_ReportsProblemOnce()
    {
        // Arrange: a document with carriage return and line feed endings and the default type, unix
        var text = Yaml.LinesCrlf("a: 1", "b: 2");

        // Act: lint
        var problems = LintDefault(text);

        // Assert: one problem on the first line
        Assert.Equal(
            [new LintProblem("a.yaml", 1, 5, RuleLevel.Error, "new-lines", "wrong new line character: expected \\n", Fixable: true)],
            problems);
    }

    /// <summary>
    ///     Validates that the empty-lines rule reports through the engine.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_TooManyBlankLines_ReportsProblem()
    {
        // Arrange: three blank lines between two keys, where the default allows two
        var text = Yaml.Lines("a: 1", string.Empty, string.Empty, string.Empty, "b: 2");

        // Act: lint
        var problems = LintDefault(text);

        // Assert: the problem is reported on the last blank line of the run
        Assert.Equal(
            [new LintProblem("a.yaml", 4, 1, RuleLevel.Error, "empty-lines", "too many blank lines (3 > 2)", Fixable: true)],
            problems);
    }

    /// <summary>
    ///     Validates that the problems of several rules are returned together in line order.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_ProblemsOfSeveralRules_AreInLineOrder()
    {
        // Arrange: a trailing space, then blank lines, then a missing final line feed
        var text = "a: 1" + Yaml.Spaces(1) + "\n\n\n\nb: 2";

        // Act: lint
        var problems = LintDefault(text);

        // Assert: the rules report in line order
        Assert.Equal(
            [(1, 5, "trailing-spaces"), (4, 1, "empty-lines"), (5, 5, "new-line-at-end-of-file")],
            Summary(problems));
    }

    /// <summary>
    ///     Validates that each token-based rule reports through the engine with its level, message, and position,
    ///     under the default settings with the rules for the document end and the order of keys turned on, and the rule
    ///     for quoted strings turned on for strings that match QUOTE only.
    /// </summary>
    /// <param name="ruleId">The rule that the text violates.</param>
    /// <param name="text">A text that violates only that rule.</param>
    /// <param name="line">The line of the problem.</param>
    /// <param name="column">The column of the problem.</param>
    /// <param name="level">The name of the level of the problem.</param>
    /// <param name="message">The message of the problem.</param>
    [Theory]
    [InlineData("braces", "---\na: { b: 1}\n...\n", 2, 5, "Error", "too many spaces inside braces")]
    [InlineData("brackets", "---\na: [ b]\n...\n", 2, 5, "Error", "too many spaces inside brackets")]
    [InlineData("colons", "---\na  : 1\n...\n", 2, 3, "Error", "too many spaces before colon")]
    [InlineData("comments", "---\na: 1 # c\n...\n", 2, 6, "Warning", "too few spaces before comment: expected 2")]
    [InlineData("comments-indentation", "---\na: 1\n  # c\n...\n", 3, 3, "Warning", "comment not indented like content")]
    [InlineData("commas", "---\na: [b,  c]\n...\n", 2, 8, "Error", "too many spaces after comma")]
    [InlineData("hyphens", "---\n-   a\n...\n", 2, 4, "Error", "too many spaces after hyphen")]
    [InlineData("indentation", "---\na:\n  b:\n     c: 1\n...\n", 4, 6, "Error", "wrong indentation: expected 4 but found 5")]
    [InlineData("document-start", "a: 1\n...\n", 1, 1, "Warning", "missing document start \"---\"")]
    [InlineData("document-end", "---\na: 1\n", 2, 1, "Error", "missing document end \"...\"")]
    [InlineData("truthy", "---\na: yes\n...\n", 2, 4, "Warning", "truthy value should be one of [false, true]")]
    [InlineData("octal-values", "---\na: 010\n...\n", 2, 7, "Error", "forbidden implicit octal value \"010\"")]
    [InlineData("float-values", "---\na: .nan\n...\n", 2, 4, "Error", "forbidden not a number value \".nan\"")]
    [InlineData("empty-values", "---\na:\n...\n", 2, 3, "Error", "empty value in block mapping")]
    [InlineData("anchors", "---\n- *a\n...\n", 2, 3, "Error", "found undeclared alias \"a\"")]
    [InlineData("key-duplicates", "---\na: 1\na: 2\n...\n", 3, 1, "Error", "duplication of key \"a\" in mapping")]
    [InlineData("key-ordering", "---\nb: 1\na: 2\n...\n", 3, 1, "Error", "wrong ordering of key \"a\" in mapping")]
    [InlineData("quoted-strings", "---\na: QUOTE\n...\n", 2, 4, "Error", "string value is not quoted")]
    public void YamlLinter_LintText_TokenRuleViolation_ReportsProblemOfThatRule(
        string ruleId,
        string text,
        int line,
        int column,
        string level,
        string message)
    {
        // Arrange: the default settings, with the rules on that the default settings leave off; quoted strings are
        // optional, and only a string that matches QUOTE must be quoted, so that the other texts stay clean
        var settings = YamlLintSettings.Default
            .WithRule("document-end", RuleSettings.Enable(RuleLevel.Error))
            .WithRule("octal-values", RuleSettings.Enable(RuleLevel.Error))
            .WithRule("empty-values", RuleSettings.Enable(RuleLevel.Error))
            .WithRule("float-values", RuleSettings.Enable(RuleLevel.Error, ("forbid-nan", OptionValue.Boolean(true))))
            .WithRule("key-ordering", RuleSettings.Enable(RuleLevel.Error))
            .WithRule(
                "quoted-strings",
                RuleSettings.Enable(
                    RuleLevel.Error,
                    ("required", OptionValue.Boolean(false)),
                    ("extra-required", OptionValue.List(["QUOTE"]))));

        // Act: lint the text
        var problems = YamlLinter.LintText(text, "a.yaml", settings).Problems;

        // Assert: exactly one problem, of the rule that the text violates, with the level of the settings; the problem is
        // fixable when its rule has a fix for it (not for an undeclared alias or a forbidden not-a-number value), and
        // fixable only with the unsafe fixes when the rule is an unsafe rule
        var hasFix = RuleCatalog.GetFixability(ruleId) != RuleFixability.None
            && !message.Contains("undeclared", StringComparison.Ordinal)
            && !message.Contains("not a number", StringComparison.Ordinal);
        var isUnsafe = RuleCatalog.GetFixSafety(ruleId) == FixSafety.Unsafe;
        Assert.Equal(
            [new LintProblem("a.yaml", line, column, Enum.Parse<RuleLevel>(level), ruleId, message, Fixable: hasFix && !isUnsafe, UnsafeFixable: hasFix && isUnsafe)],
            problems);
    }

    /// <summary>
    ///     Validates that the level comes from the settings and that the counts follow the levels.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_RelaxedPreset_ReportsLineLengthAsWarning()
    {
        // Arrange: a long line with a space and a trailing space, with the relaxed preset
        var text = Yaml.Lines("a: " + new string('x', 40) + " " + new string('y', 40) + Yaml.Spaces(1));

        // Act: lint
        var result = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Relaxed);

        // Assert: line-length is a warning and trailing-spaces is an error
        Assert.Multiple(
            () => Assert.Equal(
                [("line-length", RuleLevel.Warning), ("trailing-spaces", RuleLevel.Error)],
                result.Problems.Select(p => (p.RuleId, p.Level)).OrderBy(p => p.RuleId, StringComparer.Ordinal)),
            () => Assert.Equal(1, result.ErrorCount),
            () => Assert.Equal(1, result.WarningCount));
    }

    /// <summary>
    ///     Validates that a rule that the settings disable reports nothing.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_RuleDisabledInSettings_ReportsNothing()
    {
        // Arrange: default settings with trailing-spaces disabled
        var settings = TestSettings.LineRules.WithRule("trailing-spaces", RuleSettings.Disable());

        // Act: lint a line with a trailing space
        var result = YamlLinter.LintText(Yaml.Lines("a: 1" + Yaml.Spaces(1)), "a.yaml", settings);

        // Assert: nothing is reported
        Assert.Empty(result.Problems);
    }

    /// <summary>
    ///     Validates that the options of a rule change what is reported.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_RuleOptionsInSettings_ChangeResult()
    {
        // Arrange: line-length with a maximum of 5
        var settings = TestSettings.LineRules.WithRule(
            "line-length",
            RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Integer(5))));

        // Act: lint a line of 7 characters that has a space
        var problems = YamlLinter.LintText(Yaml.Lines("a: b c d"), "a.yaml", settings).Problems;

        // Assert: the message uses the option
        Assert.Equal(["line too long (8 > 5 characters)"], problems.Select(p => p.Message));
    }

    /// <summary>
    ///     Validates that a syntax error is reported together with the problems of the line rules.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_InvalidYaml_ReportsSyntaxAndLineRuleProblems()
    {
        // Arrange: invalid YAML (bad indentation on line 3) with a trailing space on line 2
        var text = Yaml.Lines("a:", "  b: 1" + Yaml.Spaces(1), " c: 2");

        // Act: lint
        var problems = LintDefault(text);

        // Assert: the trailing space and the syntax error are both reported
        Assert.Equal(["trailing-spaces", "syntax"], problems.Select(p => p.RuleId));
    }

    /// <summary>
    ///     Validates that a leading byte order mark character does not change line or column numbers.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_LeadingByteOrderMark_IsIgnored()
    {
        // Arrange: a text with a byte order mark character and a trailing space on line 1
        var text = char.ConvertFromUtf32(65279) + Yaml.Lines("a: 1" + Yaml.Spaces(1));

        // Act: lint
        var problems = LintDefault(text);

        // Assert: the column is the same as without the mark
        Assert.Equal([(1, 5, "trailing-spaces")], Summary(problems));
    }

    /// <summary>
    ///     Validates that the ignore patterns of a rule are matched against the display path of a text.
    /// </summary>
    [Theory]
    [InlineData("generated/a.yaml", 0)]
    [InlineData(".\\generated\\a.yaml", 0)]
    [InlineData("./generated/a.yaml", 0)]
    [InlineData("src/a.yaml", 1)]
    [InlineData("../generated/a.yaml", 1)]
    [InlineData("<text>", 1)]
    public void YamlLinter_LintText_RuleIgnore_UsesDisplayPath(string displayPath, int expectedProblems)
    {
        // Arrange: a rule that ignores the generated directory
        var settings = TestSettings.LineRules.WithRule(
            "trailing-spaces",
            RuleSettings.Enable() with { Ignore = IgnorePatternSet.Parse("generated/") });

        // Act: lint a line with a trailing space under the display path
        var problems = YamlLinter.LintText(Yaml.Lines("a: 1" + Yaml.Spaces(1)), displayPath, settings).Problems;

        // Assert: the rule is skipped only for paths that match
        Assert.Equal(expectedProblems, problems.Count);
    }

    /// <summary>
    ///     Validates that the display path is used for the problems as given.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_DisplayPath_IsReportedAsGiven()
    {
        // Arrange: a line with a trailing space
        var text = Yaml.Lines("a: 1" + Yaml.Spaces(1));

        // Act: lint under a path with a directory
        var problems = YamlLinter.LintText(text, "config/app.yaml", TestSettings.LineRules).Problems;

        // Assert: the problem has the path
        Assert.Equal("config/app.yaml", Assert.Single(problems).FilePath);
    }

    /// <summary>
    ///     Validates that a disable-line comment suppresses a problem on its own line when it trails content.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_TrailingDisableLine_SuppressesItsLine()
    {
        // Arrange: a trailing space on the line of a trailing disable-line comment, and on the next line
        var text = Yaml.Lines(
            "a: 1  # yamllint disable-line rule:trailing-spaces" + Yaml.Spaces(1),
            "b: 2" + Yaml.Spaces(1));

        // Act: lint
        var problems = LintDefault(text);

        // Assert: only line 2 is reported
        Assert.Equal([(2, 5, "trailing-spaces")], Summary(problems));
    }

    /// <summary>
    ///     Validates that a disable-line comment on a line of its own suppresses the next line only.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_OwnLineDisableLine_SuppressesNextLineOnly()
    {
        // Arrange: a disable-line comment above a line with a trailing space, and another such line below
        var text = Yaml.Lines(
            "# yamllint disable-line rule:trailing-spaces",
            "a: 1" + Yaml.Spaces(1),
            "b: 2" + Yaml.Spaces(1));

        // Act: lint
        var problems = LintDefault(text);

        // Assert: only line 3 is reported
        Assert.Equal([(3, 5, "trailing-spaces")], Summary(problems));
    }

    /// <summary>
    ///     Validates that disable and enable suppress the lines in between and take effect on their own lines.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_DisableEnableRange_SuppressesLinesInBetween()
    {
        // Arrange: trailing spaces before, inside, and after a disabled range; the comments themselves
        // also end with a space so that their own lines show when the directives take effect
        var text = Yaml.Lines(
            "a: 1" + Yaml.Spaces(1),
            "# yamllint disable rule:trailing-spaces" + Yaml.Spaces(1),
            "b: 2" + Yaml.Spaces(1),
            "# yamllint enable rule:trailing-spaces" + Yaml.Spaces(1),
            "c: 3" + Yaml.Spaces(1));

        // Act: lint
        var problems = LintDefault(text);

        // Assert: line 2 (disable takes effect on its own line) and 3 are suppressed; lines 1, 4, and 5 are reported
        Assert.Equal([1, 4, 5], problems.Select(p => p.Line));
    }

    /// <summary>
    ///     Validates that a disable without a rule list suppresses every rule until enable.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_DisableAll_SuppressesEveryRuleUntilEnable()
    {
        // Arrange: a long line and a trailing space inside a range disabled for all rules
        var longLine = "a: " + new string('x', 40) + " " + new string('y', 40);
        var text = Yaml.Lines("# yamllint disable", longLine + Yaml.Spaces(1), "# yamllint enable", longLine);

        // Act: lint
        var problems = LintDefault(text);

        // Assert: only the long line after enable is reported
        Assert.Equal([(4, 81, "line-length")], Summary(problems));
    }

    /// <summary>
    ///     Validates that disable-file on the first line suppresses everything, the syntax problem included.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_DisableFile_SuppressesEverything()
    {
        // Arrange: a file that is disabled and that has a trailing space and a syntax error
        var text = Yaml.Lines("# yamllint disable-file", "a: [1," + Yaml.Spaces(1));

        // Act: lint
        var result = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default);

        // Assert: nothing is reported, and the file still counts as checked
        Assert.Multiple(
            () => Assert.Empty(result.Problems),
            () => Assert.Equal(1, result.FilesChecked));
    }

    /// <summary>
    ///     Validates that directive-like text in scalars does not suppress anything.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_DirectiveTextInBlockScalar_DoesNotSuppress()
    {
        // Arrange: a block scalar that contains a disable directive, followed by a trailing space
        var text = Yaml.Lines("a: |", "  # yamllint disable", "  text", "b: 2" + Yaml.Spaces(1));

        // Act: lint
        var problems = LintDefault(text);

        // Assert: the trailing space is still reported
        Assert.Equal([(4, 5, "trailing-spaces")], Summary(problems));
    }

    /// <summary>
    ///     Validates that a rule directive does not suppress a syntax problem.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_DisableAllThenSyntaxError_SyntaxStillReported()
    {
        // Arrange: invalid YAML after a directive that disables every rule
        var text = Yaml.Lines("# yamllint disable", "a: [1,", "b: 2");

        // Act: lint
        var problems = LintDefault(text);

        // Assert: the syntax problem is reported
        Assert.Equal(["syntax"], problems.Select(p => p.RuleId));
    }

    /// <summary>
    ///     Validates that invalid options are reported as an exception that lists every problem.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_InvalidRuleOptions_ThrowsArgumentException()
    {
        // Arrange: settings with an option of the wrong kind
        var settings = YamlLintSettings.Default.WithRule(
            "line-length",
            RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Text("wide"))));

        // Act: lint
        var exception = Assert.Throws<ArgumentException>(() => YamlLinter.LintText("a: 1\n", "a.yaml", settings));

        // Assert: the message names the rule and the option
        Assert.Contains("line-length", exception.Message);
    }

    /// <summary>
    ///     Validates that null arguments are rejected.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: no setup required

        // Act and assert: each null argument is rejected
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => YamlLinter.LintText(null!, "a.yaml", YamlLintSettings.Default)),
            () => Assert.Throws<ArgumentNullException>(() => YamlLinter.LintText(string.Empty, null!, YamlLintSettings.Default)),
            () => Assert.Throws<ArgumentNullException>(() => YamlLinter.LintText(string.Empty, "a.yaml", null!)));
    }

    /// <summary>
    ///     Validates that the same settings can be used from many threads with identical results.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_SameSettingsFromManyThreads_GiveIdenticalResults()
    {
        // Arrange: a document with several problems and shared settings
        var text = "a: 1" + Yaml.Spaces(1) + "\n\n\n\nb: [1,\n";
        var settings = YamlLintSettings.Default;
        var expected = YamlLinter.LintText(text, "a.yaml", settings).Problems;

        // Act: lint the same text from many threads
        var results = new LintResult[64];
        Parallel.For(0, results.Length, index => results[index] = YamlLinter.LintText(text, "a.yaml", settings));

        // Assert: every result equals the sequential one
        Assert.All(results, result => Assert.Equal(expected, result.Problems));
    }

    /// <summary>
    ///     Validates that a result copies its lists and counts levels.
    /// </summary>
    [Fact]
    public void LintResult_Constructor_CopiesListsAndCountsLevels()
    {
        // Arrange: lists with two problems and a failure
        var problems = new List<LintProblem>
        {
            new("a.yaml", 1, 1, RuleLevel.Error, "line-length", "m"),
            new("a.yaml", 2, 1, RuleLevel.Warning, "line-length", "m")
        };
        var failures = new List<FileFailure> { new("b.yaml", "missing") };

        // Act: create the result and then change the source lists
        var result = new LintResult(problems, failures, 2);
        problems.Clear();
        failures.Clear();

        // Assert: the result is unaffected and has the counts
        Assert.Multiple(
            () => Assert.Equal(2, result.Problems.Count),
            () => Assert.Single(result.Failures),
            () => Assert.Equal(2, result.FilesChecked),
            () => Assert.Equal(1, result.ErrorCount),
            () => Assert.Equal(1, result.WarningCount));
    }

    /// <summary>
    ///     Validates that the lists of a result are read-only even when a consumer casts them.
    /// </summary>
    [Fact]
    public void LintResult_Lists_AreReadOnlyWhenCast()
    {
        // Arrange: a result that was created from mutable lists
        var result = new LintResult(
            [new LintProblem("a.yaml", 1, 1, RuleLevel.Error, "line-length", "m")],
            [new FileFailure("b.yaml", "missing")],
            1);

        // Act: look at the lists through their collection interfaces
        var problems = (ICollection<LintProblem>)result.Problems;
        var failures = (ICollection<FileFailure>)result.Failures;

        // Assert: both are read-only and refuse changes
        Assert.Multiple(
            () => Assert.IsNotType<List<LintProblem>>(result.Problems),
            () => Assert.IsNotType<List<FileFailure>>(result.Failures),
            () => Assert.True(problems.IsReadOnly),
            () => Assert.True(failures.IsReadOnly),
            () => Assert.Throws<NotSupportedException>(() => problems.Clear()),
            () => Assert.Throws<NotSupportedException>(() => failures.Add(new FileFailure("c.yaml", "x"))));
    }

    /// <summary>
    ///     Validates that linting a text counts the text as one checked file, with or without problems.
    /// </summary>
    [Theory]
    [InlineData("a: 1\n")]
    [InlineData("a: 1 \n")]
    public void YamlLinter_LintText_AnyText_CountsOneCheckedFile(string text)
    {
        // Arrange: a clean text and a text with a problem

        // Act: lint
        var result = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default);

        // Assert: one file was checked and there are no failures
        Assert.Multiple(
            () => Assert.Equal(1, result.FilesChecked),
            () => Assert.Empty(result.Failures));
    }

    /// <summary>
    ///     Validates that a result rejects invalid arguments.
    /// </summary>
    [Fact]
    public void LintResult_Constructor_InvalidArguments_Throw()
    {
        // Arrange: no setup required

        // Act and assert: null lists, null elements, and a negative count are rejected
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => new LintResult(null!, [], 0)),
            () => Assert.Throws<ArgumentNullException>(() => new LintResult([], null!, 0)),
            () => Assert.Throws<ArgumentNullException>(() => new LintResult([null!], [], 0)),
            () => Assert.Throws<ArgumentNullException>(() => new LintResult([], [null!], 0)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => new LintResult([], [], -1)));
    }

    /// <summary>
    ///     Validates that a problem that has a fix is marked as fixable and one that has none is not.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_FixableFlag_IsTrueOnlyForProblemsWithFix()
    {
        // Arrange: a trailing space, which the fixer fixes, and a flow mapping that a rule forbids, which it cannot fix
        var settings = new YamlLintSettings()
            .WithRule("trailing-spaces", RuleSettings.Enable())
            .WithRule("braces", RuleSettings.Enable(RuleLevel.Error, ("forbid", OptionValue.Boolean(true))));

        // Act: lint
        var problems = YamlLinter.LintText(Yaml.Lines("a: {b: 1}" + Yaml.Spaces(1)), "a.yaml", settings).Problems;

        // Assert: only the trailing-spaces problem is fixable
        Assert.Equal([("braces", false), ("trailing-spaces", true)], problems.Select(p => (p.RuleId, p.Fixable)));
    }

    /// <summary>
    ///     Validates that a finding of a fixable rule that has no fix is not marked as fixable.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_ForbiddenFlowMapping_IsNotFixable()
    {
        // Arrange: a flow mapping that the rule forbids, which has no fix
        var text = Yaml.Lines("a: {b: 1}");
        var settings = new YamlLintSettings().WithRule("braces", RuleSettings.Enable(RuleLevel.Error, ("forbid", OptionValue.Boolean(true))));

        // Act: lint
        var problem = Assert.Single(YamlLinter.LintText(text, "a.yaml", settings).Problems);

        // Assert: the problem is not fixable
        Assert.False(problem.Fixable);
    }

    /// <summary>
    ///     Validates that trailing spaces inside a block scalar are marked as not fixable, because they are data and
    ///     the fix leaves the scalar as it is.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_TrailingSpacesInBlockScalar_IsNotFixable()
    {
        // Arrange: trailing spaces inside a block scalar, which are data
        var text = Yaml.Lines("a: |", "  keep" + Yaml.Spaces(1));

        // Act: lint
        var problem = Assert.Single(YamlLinter.LintText(text, "a.yaml", new YamlLintSettings().WithRule("trailing-spaces", RuleSettings.Enable())).Problems);

        // Assert: the problem is not fixable
        Assert.False(problem.Fixable);
    }

    /// <summary>
    ///     Validates that a syntax problem is never fixable, and neither is any other problem of a document that does not parse.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_SyntaxProblem_IsNotFixable()
    {
        // Arrange: a document with an unclosed flow sequence and a trailing space
        var text = Yaml.Lines("a: [1, 2" + Yaml.Spaces(1));

        // Act: lint with the trailing-spaces rule
        var problems = YamlLinter.LintText(text, "a.yaml", new YamlLintSettings().WithRule("trailing-spaces", RuleSettings.Enable())).Problems;

        // Assert: the syntax problem and the trailing-spaces problem are both reported, and neither is fixable
        Assert.Multiple(
            () => Assert.Contains(problems, p => p.RuleId == "syntax"),
            () => Assert.Contains(problems, p => p.RuleId == "trailing-spaces"),
            () => Assert.All(problems, p => Assert.False(p.Fixable)));
    }

    /// <summary>
    ///     Validates that a problem of a valid document at the default settings is fixable when the fixer can fix it.
    /// </summary>
    [Fact]
    public void YamlLinter_LintText_MissingDocumentStart_IsFixable()
    {
        // Arrange: a document without the start marker that the default settings require
        // Act: lint
        var problems = YamlLinter.LintText("a: 1\n", "a.yaml", YamlLintSettings.Default).Problems;

        // Assert: the problem is reported and is fixable
        var problem = Assert.Single(problems);
        Assert.Multiple(
            () => Assert.Equal("document-start", problem.RuleId),
            () => Assert.True(problem.Fixable));
    }
}
