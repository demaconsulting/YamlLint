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

using System.Text;
using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Linting;
using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Linting;

/// <summary>
///     Integration tests for the Linting subsystem: the engine together with the real rules, the real
///     file selection, and settings that were loaded from configuration text.
/// </summary>
public class LintingSubsystemTests
{
    /// <summary>
    ///     For each implemented rule, a text that violates it. Adding a rule to the catalog requires adding
    ///     its sample here, which proves that the rule reaches the engine.
    /// </summary>
    private static readonly Dictionary<string, string> ViolationSamples = new(StringComparer.Ordinal)
    {
        ["trailing-spaces"] = "---\na: 1 \n...\n",
        ["line-length"] = "---\na: " + new string('x', 40) + " " + new string('y', 40) + "\n...\n",
        ["new-line-at-end-of-file"] = "---\na: 1\n...",
        ["new-lines"] = "---\r\na: 1\r\n...\r\n",
        ["empty-lines"] = "---\na: 1\n\n\n\nb: 2\n...\n",
        ["braces"] = "---\na: { b: 1}\n...\n",
        ["brackets"] = "---\na: [ b]\n...\n",
        ["colons"] = "---\na  : 1\n...\n",
        ["comments"] = "---\na: 1 # c\n...\n",
        ["comments-indentation"] = "---\na: 1\n  # c\n...\n",
        ["commas"] = "---\na: [b,  c]\n...\n",
        ["hyphens"] = "---\n-   a\n...\n",
        ["indentation"] = "---\na:\n  b:\n     c: 1\n...\n",
        ["document-start"] = "a: 1\n...\n",
        ["document-end"] = "---\na: 1\n",
        ["truthy"] = "---\na: yes\n...\n",
        ["octal-values"] = "---\na: 010\n...\n",
        ["float-values"] = "---\na: .inf\n...\n",
        ["empty-values"] = "---\na:\n...\n",
        ["anchors"] = "---\n- *a\n...\n",
        ["key-duplicates"] = "---\na: 1\na: 2\n...\n",
        ["key-ordering"] = "---\nb: 1\na: 2\n...\n",
        ["quoted-strings"] = "---\na: QUOTE\n...\n"
    };

    /// <summary>
    ///     Validates that every implemented rule reports through the engine.
    /// </summary>
    [Fact]
    public void LintingSubsystem_ImplementedRules_EachReportsThroughEngine()
    {
        // Arrange: a sample for every implemented rule, and the default settings with the rules that the default
        // settings leave off turned on (float-values with its option that forbids infinite values); quoted-strings
        // only asks for strings that match QUOTE to be quoted, so that the samples of the other rules stay clean
        var implemented = RuleCatalog.ImplementedRuleIds;
        var settings = YamlLintSettings.Default
            .WithRule("document-end", RuleSettings.Enable(RuleLevel.Error))
            .WithRule("octal-values", RuleSettings.Enable(RuleLevel.Error))
            .WithRule("empty-values", RuleSettings.Enable(RuleLevel.Error))
            .WithRule("float-values", RuleSettings.Enable(RuleLevel.Error, ("forbid-inf", OptionValue.Boolean(true))))
            .WithRule("key-ordering", RuleSettings.Enable(RuleLevel.Error))
            .WithRule(
                "quoted-strings",
                RuleSettings.Enable(
                    RuleLevel.Error,
                    ("required", OptionValue.Boolean(false)),
                    ("extra-required", OptionValue.List(["QUOTE"]))));

        // Act: lint each sample
        var reported = implemented.ToDictionary(
            id => id,
            id => YamlLinter.LintText(ViolationSamples[id], "a.yaml", settings).Problems.Select(p => p.RuleId).ToList());

        // Assert: every implemented rule has a sample, and the sample reports exactly its rule
        Assert.Multiple(
            () => Assert.Equal([.. implemented], ViolationSamples.Keys.Order(StringComparer.Ordinal)),
            () => Assert.All(reported, pair => Assert.Equal([pair.Key], pair.Value.Distinct())));
    }

    /// <summary>
    ///     Validates that a syntax problem and the line rule problems of one file are reported together.
    /// </summary>
    [Fact]
    public void LintingSubsystem_InvalidYaml_ReportsSyntaxProblemAndLineRulesStillRun()
    {
        // Arrange: invalid YAML with a trailing space and a missing final line feed
        var text = "a:\n  b: 1 \n c: 2";

        // Act: lint
        var problems = YamlLinter.LintText(text, "a.yaml", TestSettings.LineRules).Problems;

        // Assert: the line rules report and the syntax error is reported, all in order
        Assert.Equal(
            [(2, "trailing-spaces"), (3, "syntax"), (3, "new-line-at-end-of-file")],
            problems.Select(p => (p.Line, p.RuleId)));
    }

    /// <summary>
    ///     Validates that YAML which yamllint rejects and the YAML reader accepts (a tab after a flow sequence, a bare
    ///     document after a document end marker) is reported with the syntax problem, together with the line rules.
    /// </summary>
    [Fact]
    public void LintingSubsystem_TextThatYamllintRejects_ReportsSyntaxProblem()
    {
        // Arrange: the two texts of the bug report, the first with a trailing space as well
        var tab = "[ots]\t\n";
        var bare = "---\nscalar\n...\nkey: value\n";

        // Act: lint each with the line rules
        var tabProblems = YamlLinter.LintText(tab, "a.yaml", TestSettings.LineRules).Problems;
        var bareProblems = YamlLinter.LintText(bare, "a.yaml", TestSettings.LineRules).Problems;

        // Assert: the syntax problem is at the position that yamllint reports; the trailing-spaces finding at the same
        // position gives way to it, as it does in yamllint
        Assert.Multiple(
            () => Assert.Equal([(1, 6, "syntax")], tabProblems.Select(p => (p.Line, p.Column, p.RuleId))),
            () => Assert.Equal([(4, 1, "syntax")], bareProblems.Select(p => (p.Line, p.Column, p.RuleId))));
    }

    /// <summary>
    ///     Validates that no text, however malformed, makes the linter throw, and that every problem lies inside the
    ///     text and has a rule.
    /// </summary>
    [Fact]
    public void LintingSubsystem_EdgeInputs_NeverThrow()
    {
        // Arrange: the edge cases, every prefix of a rich document, and that document with one character inserted
        // at every position, with every rule enabled
        var texts = EdgeInputs.All;

        // Act and Assert: lint each text; no exception, and every problem is positioned and named
        Assert.NotEmpty(texts);
        foreach (var text in texts)
        {
            var problems = YamlLinter.LintText(text, "a.yaml", EdgeInputs.AllRules).Problems;
            Assert.All(problems, problem =>
            {
                Assert.True(problem.Line >= 1 && problem.Column >= 1, $"{problem.RuleId} at {problem.Line}:{problem.Column} in: {text}");
                Assert.False(string.IsNullOrEmpty(problem.RuleId));
            });
        }
    }

    /// <summary>
    ///     Validates that a verbatim tag that is not a valid URI is a syntax problem and that the line rules still run.
    /// </summary>
    [Fact]
    public void LintingSubsystem_TagThatIsNotAUri_ReportsSyntaxProblem()
    {
        // Arrange: a verbatim tag from the YAML specification examples that is not a valid URI, and a trailing space
        var text = "- !<$:?> foo\n- bar" + Yaml.Spaces(1) + "\n";

        // Act: lint
        var problems = YamlLinter.LintText(text, "a.yaml", TestSettings.LineRules).Problems;

        // Assert: the syntax problem is reported together with the trailing space found by the line rules
        Assert.Multiple(
            () => Assert.Single(problems, p => p.RuleId == "syntax"),
            () => Assert.Single(problems, p => p.RuleId == "trailing-spaces"));
    }
    /// <summary>
    ///     Validates that the token-based rules report on the text before a syntax error, together with the syntax
    ///     problem and the line rules.
    /// </summary>
    [Fact]
    public void LintingSubsystem_InvalidYaml_TokenRulesStillRunBeforeTheError()
    {
        // Arrange: a document without start marker, a trailing space, and a quoted scalar that is never closed
        var text = "a: 1 \nb: 'x\n";

        // Act: lint with the default settings
        var problems = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems;

        // Assert: the missing marker, the trailing space, and the syntax error, in line and column order
        Assert.Equal(
            [(1, 1, "document-start"), (1, 5, "trailing-spaces"), (2, 4, "syntax")],
            problems.Select(p => (p.Line, p.Column, p.RuleId)));
    }

    /// <summary>
    ///     Validates that a token-based rule finding at the position of the syntax problem is dropped, and that
    ///     the syntax problem is kept, and that only the first finding there is dropped.
    /// </summary>
    [Fact]
    public void LintingSubsystem_FindingAtSyntaxPosition_IsReplacedBySyntaxProblem()
    {
        // Arrange: a text that starts with a closing bracket, which is a syntax error at 1:1, where the start
        // marker is missing and, with the end marker required too, the end marker is missing as well
        var text = Yaml.Lines("]");
        var startOnly = new YamlLintSettings().WithRule("document-start", RuleSettings.Enable(RuleLevel.Warning));
        var both = startOnly.WithRule("document-end", RuleSettings.Enable(RuleLevel.Warning));

        // Act: lint with each set of settings
        var withStart = YamlLinter.LintText(text, "a.yaml", startOnly).Problems;
        var withBoth = YamlLinter.LintText(text, "a.yaml", both).Problems;

        // Assert: the finding is replaced by the syntax problem; with two findings there, the first in the order
        // of the problems (document-end) is dropped and the second stays
        Assert.Multiple(
            () => Assert.Equal([("syntax", 1, 1)], withStart.Select(p => (p.RuleId, p.Line, p.Column))),
            () => Assert.Equal(
                [("document-start", 1, 1), ("syntax", 1, 1)],
                withBoth.Select(p => (p.RuleId, p.Line, p.Column))));
    }

    /// <summary>
    ///     Validates that directives suppress the findings of the token-based rules by rule, by line, and by
    ///     range, and not the findings of other rules.
    /// </summary>
    [Fact]
    public void LintingSubsystem_Directives_SuppressTokenRuleFindings()
    {
        // Arrange: three documents without the start marker, each with a directive for document-start, and one
        // whose directive names another rule
        var byRule = Yaml.Lines("# yamllint disable rule:document-start", "a: 1");
        var byLine = Yaml.Lines("# yamllint disable-line rule:document-start", "a: 1");
        var all = Yaml.Lines("# yamllint disable", "a: 1");
        var other = Yaml.Lines("# yamllint disable rule:line-length", "a: 1");

        // Act: lint each with the default settings
        var results = new[] { byRule, byLine, all, other }
            .Select(text => YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems)
            .ToArray();

        // Assert: the first three are suppressed, and the directive for another rule does not suppress
        Assert.Multiple(
            () => Assert.Empty(results[0]),
            () => Assert.Empty(results[1]),
            () => Assert.Empty(results[2]),
            () => Assert.Equal([("document-start", 2)], results[3].Select(p => (p.RuleId, p.Line))));
    }

    /// <summary>
    ///     Validates that directives suppress the findings of the spacing rules by rule, by line, and by range, and
    ///     not the findings of other rules.
    /// </summary>
    [Fact]
    public void LintingSubsystem_Directives_SuppressSpacingRuleFindings()
    {
        // Arrange: spaces before a colon with a directive for the line, a comma with a directive for the line, a
        // hyphen inside a disabled range and one after it, and a colon with a directive for another rule
        var byLine = Yaml.Lines("---", "# yamllint disable-line rule:colons", "a  : 1");
        var byLineComma = Yaml.Lines("---", "# yamllint disable-line rule:commas", "b: [x,y]");
        var byRange = Yaml.Lines("---", "# yamllint disable rule:hyphens", "- x", "-   y", "# yamllint enable rule:hyphens", "-   z");
        var other = Yaml.Lines("---", "# yamllint disable rule:commas", "a  : 1");

        // Act: lint each with the default settings
        var results = new[] { byLine, byLineComma, byRange, other }
            .Select(text => YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems)
            .ToArray();

        // Assert: the suppressed findings are gone, the one after the range and the one for another rule remain
        Assert.Multiple(
            () => Assert.Empty(results[0]),
            () => Assert.Empty(results[1]),
            () => Assert.Equal([("hyphens", 6)], results[2].Select(p => (p.RuleId, p.Line))),
            () => Assert.Equal([("colons", 3)], results[3].Select(p => (p.RuleId, p.Line))));
    }
    /// <summary>
    ///     Validates that directives suppress the findings of the flow collection rules by line and by range, and not
    ///     the findings of other rules.
    /// </summary>
    [Fact]
    public void LintingSubsystem_Directives_SuppressFlowCollectionRuleFindings()
    {
        // Arrange: a flow mapping with a directive for the line, a flow sequence with a directive for the rule
        // before it, and a flow mapping with a directive for another rule
        var byLine = Yaml.Lines("---", "# yamllint disable-line rule:braces", "a: { b}");
        var byRange = Yaml.Lines("---", "# yamllint disable rule:brackets", "a: [ b]", "# yamllint enable rule:brackets", "c: [ d]");
        var other = Yaml.Lines("---", "# yamllint disable rule:brackets", "a: { b}");

        // Act: lint each with the default settings
        var results = new[] { byLine, byRange, other }
            .Select(text => YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems)
            .ToArray();

        // Assert: the suppressed findings are gone, and the others remain
        Assert.Multiple(
            () => Assert.Empty(results[0]),
            () => Assert.Equal([("brackets", 5)], results[1].Select(p => (p.RuleId, p.Line))),
            () => Assert.Equal([("braces", 3)], results[2].Select(p => (p.RuleId, p.Line))));
    }

    /// <summary>
    ///     Validates that directives suppress the findings of the comment rules by line and by range, and not the
    ///     findings of other rules.
    /// </summary>
    [Fact]
    public void LintingSubsystem_Directives_SuppressCommentRuleFindings()
    {
        // Arrange: a close comment with a directive for the line, a comment that is indented wrongly inside a range
        // that is disabled and one after it, and a close comment with a directive for the other comment rule
        var byLine = Yaml.Lines("---", "# yamllint disable-line rule:comments", "a: 1 #c");
        var byRange = Yaml.Lines(
            "---",
            "# yamllint disable rule:comments-indentation",
            "a: 1",
            "  # c",
            "# yamllint enable rule:comments-indentation",
            "b: 2",
            "  # d",
            "c: 3");
        var other = Yaml.Lines("---", "# yamllint disable rule:comments-indentation", "a: 1 # c");

        // Act: lint each with the default settings
        var results = new[] { byLine, byRange, other }
            .Select(text => YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems)
            .ToArray();

        // Assert: the suppressed findings are gone, and the others remain
        Assert.Multiple(
            () => Assert.Empty(results[0]),
            () => Assert.Equal([("comments-indentation", 7)], results[1].Select(p => (p.RuleId, p.Line))),
            () => Assert.Equal([("comments", 3)], results[2].Select(p => (p.RuleId, p.Line))));
    }

    /// <summary>
    ///     Validates that directives suppress by rule, by line, and by file, and not the syntax problem.
    /// </summary>
    [Fact]
    public void LintingSubsystem_Directives_SuppressByRuleLineAndFile()
    {
        // Arrange: three documents that use disable with a rule list, disable-line, and disable-file
        var byRule = Yaml.Lines("# yamllint disable rule:trailing-spaces", "a: 1" + Yaml.Spaces(1));
        var byLine = Yaml.Lines("a: 1  # yamllint disable-line" + Yaml.Spaces(1), "b: 2" + Yaml.Spaces(1));
        var byFile = Yaml.Lines("# yamllint disable-file", "a: [1," + Yaml.Spaces(1));
        var syntax = Yaml.Lines("# yamllint disable", "a: [1,");

        // Act: lint each
        var results = new[] { byRule, byLine, byFile, syntax }
            .Select(text => YamlLinter.LintText(text, "a.yaml", TestSettings.LineRules).Problems)
            .ToArray();

        // Assert: the rule list and the line are suppressed, the file is skipped, the syntax problem stays
        Assert.Multiple(
            () => Assert.Empty(results[0]),
            () => Assert.Equal([2], results[1].Select(p => p.Line)),
            () => Assert.Empty(results[2]),
            () => Assert.Equal(["syntax"], results[3].Select(p => p.RuleId)));
    }

    /// <summary>
    ///     Validates that levels, disabled rules, and per-rule ignore patterns from loaded configuration are honored.
    /// </summary>
    [Fact]
    public void LintingSubsystem_LevelsDisabledRulesAndRuleIgnore_AreHonored()
    {
        // Arrange: settings loaded from configuration text with a warning, a disabled rule, and a rule ignore
        var loaded = SettingsLoader.Parse(
            Yaml.Lines(
                "extends: default",
                "rules:",
                "  line-length:",
                "    max: 20",
                "    level: warning",
                "  empty-lines: disable",
                "  document-start: disable",
                "  trailing-spaces:",
                "    ignore: |",
                "      legacy/"),
            "config.yaml");
        Assert.True(loaded.Succeeded, string.Join(Environment.NewLine, loaded.Diagnostics));
        var settings = loaded.Settings!;
        var text = Yaml.Lines("a: " + new string('x', 10) + " " + new string('y', 10) + Yaml.Spaces(1), string.Empty, string.Empty, string.Empty, "b: 1");

        // Act: lint the text under a path that is not ignored and one that is
        var normal = YamlLinter.LintText(text, "src/a.yaml", settings).Problems;
        var legacy = YamlLinter.LintText(text, "legacy/a.yaml", settings).Problems;

        // Assert: line-length is a warning, empty-lines is off, and trailing-spaces is skipped under legacy/
        Assert.Multiple(
            () => Assert.Equal(
                [("line-length", RuleLevel.Warning), ("trailing-spaces", RuleLevel.Error)],
                normal.Select(p => (p.RuleId, p.Level))),
            () => Assert.Equal([("line-length", RuleLevel.Warning)], legacy.Select(p => (p.RuleId, p.Level))));
    }

    /// <summary>
    ///     Validates that problems are ordered, counted by level, and carry all their fields.
    /// </summary>
    [Fact]
    public void LintingSubsystem_Problems_AreOrderedAndCounted()
    {
        // Arrange: relaxed settings and a text with two warnings and two errors on different lines
        var text = "a: 1 \n\n\n\nb: " + new string('x', 40) + " " + new string('y', 40);

        // Act: lint
        var result = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Relaxed);

        // Assert: line order, level counts, and the fields of the first problem
        Assert.Multiple(
            () => Assert.Equal([1, 4, 5, 5], result.Problems.Select(p => p.Line)),
            () => Assert.Equal(2, result.ErrorCount),
            () => Assert.Equal(2, result.WarningCount),
            () => Assert.Equal(
                new LintProblem("a.yaml", 1, 5, RuleLevel.Error, "trailing-spaces", "trailing spaces", true),
                result.Problems[0]));
    }

    /// <summary>
    ///     Validates that a loaded configuration file selects and lints files end to end.
    /// </summary>
    [Fact]
    public async Task LintingSubsystem_ConfigurationFile_LintsSelectedFiles()
    {
        // Arrange: a configuration in a project folder with an ignore, a rule level, and a file pattern, and
        // a tree with a generated folder, a source folder, and a file that does not match the patterns
        using var temp = new TempDirectory();
        var configPath = temp.WriteFile(
            "project/.yamllint.yaml",
            Yaml.Lines(
                "extends: default",
                "yaml-files:",
                "  - '*.yaml'",
                "ignore: |",
                "  generated/",
                "rules:",
                "  document-start: disable",
                "  trailing-spaces:",
                "    level: warning"));
        temp.WriteFile("project/generated/a.yaml", "a: 1 \n");
        temp.WriteFile("project/src/b.yaml", "b: 1 \n");
        temp.WriteFile("project/src/c.yml", "c: 1 \n");
        var settings = (await SettingsLoader.LoadFileAsync(configPath, TestContext.Current.CancellationToken)).Settings!;

        // Act: lint the project folder with the settings root at the folder of the configuration
        var result = await YamlLinter.LintFilesAsync(
            new LintFilesRequest
            {
                Settings = settings,
                WorkingDirectory = temp.Path,
                SettingsRoot = temp.Combine("project"),
                Paths = [temp.Combine("project")]
            },
            TestContext.Current.CancellationToken);

        // Assert: the configuration file itself is a YAML file and is checked too, but only the matching
        // file outside the ignored folder has a problem, with the configured level
        Assert.Multiple(
            () => Assert.Equal(2, result.FilesChecked),
            () => Assert.Equal(
                [("project/src/b.yaml", RuleLevel.Warning, "trailing-spaces")],
                result.Problems.Select(p => (p.FilePath, p.Level, p.RuleId))),
            () => Assert.Equal(1, result.WarningCount));
    }

    /// <summary>
    ///     Validates that a missing path and an undecodable file do not stop the run.
    /// </summary>
    [Fact]
    public async Task LintingSubsystem_MissingAndInvalidFiles_DoNotStopRun()
    {
        // Arrange: a missing path, a file with invalid bytes, and a file with a problem
        using var temp = new TempDirectory();
        await File.WriteAllBytesAsync(temp.Combine("binary.yaml"), [0x80, 0x81, 0x0A], TestContext.Current.CancellationToken);
        temp.WriteFile("bad.yaml", "a: 1 \n");

        // Act: lint all three
        var result = await YamlLinter.LintFilesAsync(
            new LintFilesRequest
            {
                Settings = TestSettings.LineRules,
                WorkingDirectory = temp.Path,
                Paths = ["missing.yaml", "binary.yaml", "bad.yaml"]
            },
            TestContext.Current.CancellationToken);

        // Assert: two failures, one checked file, one problem, and the failure of the file names its encoding
        Assert.Multiple(
            () => Assert.Equal(["missing.yaml", "binary.yaml"], result.Failures.Select(f => f.Path)),
            () => Assert.Contains("UTF-8", result.Failures[1].Message),
            () => Assert.Equal(1, result.FilesChecked),
            () => Assert.Equal(["bad.yaml"], result.Problems.Select(p => p.FilePath)));
    }

    /// <summary>
    ///     Validates that a file that cannot be read is a failure with the cannot-read message and does not stop
    ///     the run.
    /// </summary>
    [Fact]
    public async Task LintingSubsystem_UnreadableFile_IsFailureAndDoesNotStopRun()
    {
        // Arrange: a file that cannot be read (held open exclusively on Windows, without permissions elsewhere)
        // and a file with a problem
        using var temp = new TempDirectory();
        var lockedPath = temp.WriteFile("locked.yaml", "a: 1\n");
        temp.WriteFile("bad.yaml", "a: 1 \n");
        using var release = MakeUnreadable(lockedPath);

        // The set-up must really prevent reading, which a user with all permissions (such as root) defeats
        Assert.SkipWhen(CanRead(lockedPath), "The file cannot be made unreadable on this machine, or the user may read it anyway.");

        // Act: lint the directory
        var result = await YamlLinter.LintFilesAsync(
            new LintFilesRequest { Settings = TestSettings.LineRules, WorkingDirectory = temp.Path },
            TestContext.Current.CancellationToken);

        // Assert: the locked file is a failure that says it cannot be read, and the other file is still linted
        var failure = Assert.Single(result.Failures);
        Assert.Multiple(
            () => Assert.Equal("locked.yaml", failure.Path),
            () => Assert.StartsWith("cannot read the file", failure.Message, StringComparison.Ordinal),
            () => Assert.Equal(1, result.FilesChecked),
            () => Assert.Equal(["bad.yaml"], result.Problems.Select(p => p.FilePath)));
    }

    /// <summary>
    ///     Makes a file unreadable for the current user in the way that the operating system supports: an
    ///     exclusive lock on Windows, which ignores permissions of the owner, and no permissions elsewhere, because
    ///     the other systems ignore sharing modes.
    /// </summary>
    /// <param name="path">The full path of the file.</param>
    /// <returns>An object that makes the file readable again when it is disposed.</returns>
    private static IDisposable MakeUnreadable(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            return new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }

        var original = File.GetUnixFileMode(path);
        File.SetUnixFileMode(path, UnixFileMode.None);
        return new RestoreMode(path, original);
    }

    /// <summary>
    ///     Determines whether a file can be read right now.
    /// </summary>
    /// <param name="path">The full path of the file.</param>
    /// <returns><see langword="true"/> when the file can be opened for reading.</returns>
    private static bool CanRead(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    ///     Restores the permissions of a file when disposed, so that the temporary folder can be deleted.
    /// </summary>
    /// <param name="path">The full path of the file.</param>
    /// <param name="mode">The permissions to restore.</param>
    private sealed class RestoreMode(string path, UnixFileMode mode) : IDisposable
    {
        /// <inheritdoc />
        public void Dispose()
        {
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(path, mode);
            }
        }
    }

    /// <summary>
    ///     Validates that the paths of a lint request cannot be changed by the caller who made it or by a
    ///     consumer, also through a cast.
    /// </summary>
    [Fact]
    public async Task LintingSubsystem_RequestPaths_CannotBeChangedByCallerOrConsumer()
    {
        // Arrange: a request made from a list that the caller keeps, and a file that the list names
        using var temp = new TempDirectory();
        temp.WriteFile("bad.yaml", "a: 1 \n");
        temp.WriteFile("other.yaml", "b: 2 \n");
        var callerList = new List<string> { "bad.yaml" };
        var request = new LintFilesRequest { Settings = TestSettings.LineRules, WorkingDirectory = temp.Path, Paths = callerList };

        // Act: change the caller's list, try to change the list of the request through its interface, and lint
        callerList.Add("other.yaml");
        callerList.Clear();
        var paths = (ICollection<string>)request.Paths;
        var result = await YamlLinter.LintFilesAsync(request, TestContext.Current.CancellationToken);

        // Assert: the request still has its one path, refuses changes, and lints only that path
        Assert.Multiple(
            () => Assert.Equal(["bad.yaml"], request.Paths),
            () => Assert.Throws<NotSupportedException>(() => paths.Add("other.yaml")),
            () => Assert.Throws<NotSupportedException>(() => paths.Clear()),
            () => Assert.Equal(["bad.yaml"], request.Paths),
            () => Assert.Equal(["bad.yaml"], result.Problems.Select(p => p.FilePath)));
    }

    /// <summary>
    ///     Validates that invalid options of several rules are all reported by the call, before any file is
    ///     checked.
    /// </summary>
    [Fact]
    public void LintingSubsystem_InvalidOptions_AreReportedTogetherBeforeAnyFileIsChecked()
    {
        // Arrange: a file that would have problems, and settings with invalid options for three rules
        using var temp = new TempDirectory();
        temp.WriteFile("a.yaml", "a: 1 \n");
        var settings = YamlLintSettings.Default
            .WithRule("line-length", RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Text("wide"))))
            .WithRule("empty-lines", RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Integer(-1))))
            .WithRule("new-lines", RuleSettings.Enable(RuleLevel.Error, ("type", OptionValue.Text("mac"))));
        var request = new LintFilesRequest { Settings = settings, WorkingDirectory = temp.Path };

        // Act: lint a text and the files; the files call must throw itself, not return a task
        var textException = Assert.Throws<ArgumentException>(() => YamlLinter.LintText("a: 1\n", "a.yaml", settings));
        Task<LintResult>? started = null;
        var filesException = Assert.Throws<ArgumentException>(() =>
        {
            started = YamlLinter.LintFilesAsync(request, TestContext.Current.CancellationToken);
        });

        // Assert: both messages name all three rules, and no run was started
        Assert.Multiple(
            () => Assert.Null(started),
            () => Assert.All(
                new[] { textException, filesException },
                exception => Assert.All(
                    new[] { "\"line-length\"", "\"empty-lines\"", "\"new-lines\"" },
                    rule => Assert.Contains(rule, exception.Message))));
    }

    /// <summary>
    ///     Validates that files in every supported encoding are decoded and linted with the byte order mark
    ///     removed, so that positions are those of the text.
    /// </summary>
    [Theory]
    [MemberData(nameof(EncodingsWithMark))]
    public async Task LintingSubsystem_EncodedFile_IsDecodedAndLinted(Encoding encoding)
    {
        // Arrange: a file in the encoding, behind its byte order mark, with a trailing space on line 2
        using var temp = new TempDirectory();
        byte[] bytes = [.. encoding.GetPreamble(), .. encoding.GetBytes("a: 1\nb: 2 \n")];
        await File.WriteAllBytesAsync(temp.Combine("a.yaml"), bytes, TestContext.Current.CancellationToken);

        // Act: lint the file
        var result = await YamlLinter.LintFilesAsync(
            new LintFilesRequest { Settings = TestSettings.LineRules, WorkingDirectory = temp.Path },
            TestContext.Current.CancellationToken);

        // Assert: the file was checked and the problem is where the text puts it
        Assert.Multiple(
            () => Assert.Empty(result.Failures),
            () => Assert.Equal(1, result.FilesChecked),
            () => Assert.Equal(
                [new LintProblem("a.yaml", 2, 5, RuleLevel.Error, "trailing-spaces", "trailing spaces", true)],
                result.Problems));
    }

    /// <summary>
    ///     Gets the encodings that have a byte order mark.
    /// </summary>
    /// <returns>One row for each of UTF-8, UTF-16 in both byte orders, and UTF-32 in both byte orders.</returns>
    public static TheoryData<Encoding> EncodingsWithMark() =>
    [
        new UTF8Encoding(true),
        new UnicodeEncoding(false, true),
        new UnicodeEncoding(true, true),
        new UTF32Encoding(false, true),
        new UTF32Encoding(true, true)
    ];

    /// <summary>
    ///     Validates that a text that was decoded from a file is encoded back to the bytes of the file, with its encoding and
    ///     byte order mark.
    /// </summary>
    /// <param name="encoding">The encoding of the file.</param>
    [Theory]
    [MemberData(nameof(EncodingsWithMark))]
    public void LintingSubsystem_EncodedFile_EncodesBackToTheSameEncodingAndMark(Encoding encoding)
    {
        // Arrange: the bytes of a file in the encoding, behind its byte order mark
        byte[] bytes = [.. encoding.GetPreamble(), .. encoding.GetBytes("a: \u00E9\n")];

        // Act: decode the file and encode the text again
        var decoded = SourceReader.TryDecode(bytes, out var text, out var error);
        var encoded = SourceReader.TryEncode(text, bytes, out var written, out var encodeError);

        // Assert: the bytes are the same, so a file that is fixed keeps its encoding and mark
        Assert.Multiple(
            () => Assert.True(decoded, error),
            () => Assert.True(encoded, encodeError),
            () => Assert.Equal("a: \u00E9\n", text),
            () => Assert.Equal(bytes, written));
    }

    /// <summary>
    ///     Validates that a text that cannot be encoded is reported as a failure and does not throw.
    /// </summary>
    [Fact]
    public void LintingSubsystem_TextThatCannotBeEncoded_IsReportedNotThrown()
    {
        // Arrange: the bytes of a UTF-16 file, and a text with an unpaired surrogate
        var encoding = new UnicodeEncoding(false, true);
        byte[] bytes = [.. encoding.GetPreamble(), .. encoding.GetBytes("a: 1\n")];

        // Act: encode the text back
        var encoded = SourceReader.TryEncode("a: \uD800\n", bytes, out var written, out var error);

        // Assert: a failure that names the encoding, with no bytes
        Assert.Multiple(
            () => Assert.False(encoded),
            () => Assert.Empty(written),
            () => Assert.Equal("the text cannot be encoded as UTF-16", error));
    }

    /// <summary>
    ///     Validates that a problem is marked fixable when its rule has a fix and not when it has none, and that the
    ///     problem of a syntax error is never fixable.
    /// </summary>
    [Fact]
    public void LintingSubsystem_Problems_AreMarkedFixableOnlyWhenARuleCanFixThem()
    {
        // Arrange: a trailing space, a trailing space inside a block scalar, a forbidden flow mapping, and later a syntax error
        var settings = TestSettings.LineRules
            .WithRule("braces", RuleSettings.Enable(RuleLevel.Error, ("forbid", OptionValue.Boolean(true))));
        var text = Yaml.Lines("a: 1" + Yaml.Spaces(1), "b: {c: 1}", "d: |", "  e" + Yaml.Spaces(1));
        var invalid = Yaml.Lines("a: 1" + Yaml.Spaces(1), "b: [1");

        // Act: lint both texts
        var problems = YamlLinter.LintText(text, "a.yaml", settings).Problems;
        var invalidProblems = YamlLinter.LintText(invalid, "a.yaml", settings).Problems;

        // Assert: only the first trailing space has a fix (the one inside the block scalar is data), and nothing in a text
        // with a syntax error has one
        Assert.Multiple(
            () => Assert.Equal(
                [("trailing-spaces", 1, true), ("braces", 2, false), ("trailing-spaces", 4, false)],
                problems.Select(problem => (problem.RuleId, problem.Line, problem.Fixable))),
            () => Assert.Contains(invalidProblems, problem => problem.RuleId == "syntax"),
            () => Assert.All(invalidProblems, problem => Assert.False(problem.Fixable)));
    }

    /// <summary>
    ///     Validates that one settings instance can be used by many concurrent runs, of text and of files,
    ///     with independent and identical results.
    /// </summary>
    [Fact]
    public async Task LintingSubsystem_SharedSettings_ConcurrentRuns_GiveIdenticalResults()
    {
        // Arrange: shared settings, a tree with several problems, and the sequential results
        using var temp = new TempDirectory();
        temp.WriteFile("a.yaml", "a: 1 \n\n\n\nb: [1,\n");
        temp.WriteFile("sub/b.yaml", "b: 2 \n");
        var settings = TestSettings.LineRules;
        var request = new LintFilesRequest { Settings = settings, WorkingDirectory = temp.Path };
        var expectedFiles = await YamlLinter.LintFilesAsync(request, TestContext.Current.CancellationToken);
        var expectedText = YamlLinter.LintText("a: 1 \n", "t.yaml", settings);

        // Act: run many file lints and text lints at the same time with the same settings
        var fileRuns = Enumerable.Range(0, 24)
            .Select(_ => Task.Run(() => YamlLinter.LintFilesAsync(request, TestContext.Current.CancellationToken), TestContext.Current.CancellationToken))
            .ToArray();
        var textRuns = Enumerable.Range(0, 24)
            .Select(_ => Task.Run(() => YamlLinter.LintText("a: 1 \n", "t.yaml", settings), TestContext.Current.CancellationToken))
            .ToArray();
        var files = await Task.WhenAll(fileRuns);
        var texts = await Task.WhenAll(textRuns);

        // Assert: every run equals the sequential one, in order, with the same counts
        Assert.Multiple(
            () => Assert.NotEmpty(expectedFiles.Problems),
            () => Assert.All(files, run => Assert.Equal(expectedFiles.Problems, run.Problems)),
            () => Assert.All(files, run => Assert.Equal(
                (expectedFiles.FilesChecked, expectedFiles.ErrorCount, expectedFiles.WarningCount),
                (run.FilesChecked, run.ErrorCount, run.WarningCount))),
            () => Assert.All(texts, run => Assert.Equal(expectedText.Problems, run.Problems)));
    }

    /// <summary>
    ///     Validates that ranges that are disabled and enabled again suppress only the lines in between, and
    ///     that directive-like text in scalars suppresses nothing.
    /// </summary>
    [Fact]
    public void LintingSubsystem_DirectiveRangesAndScalarText_SuppressOnlyInRealComments()
    {
        // Arrange: a range for one rule, then text that resembles directives in a quoted and a block scalar
        var text = Yaml.Lines(
            "a: 1" + Yaml.Spaces(1),
            "# yamllint disable rule:trailing-spaces",
            "b: 2" + Yaml.Spaces(1),
            "# yamllint enable rule:trailing-spaces",
            "c: 3" + Yaml.Spaces(1),
            "d: \"# yamllint disable-line\"" + Yaml.Spaces(1),
            "e: |",
            "  # yamllint disable",
            "  text" + Yaml.Spaces(1),
            "f: 4" + Yaml.Spaces(1));

        // Act: lint
        var problems = YamlLinter.LintText(text, "a.yaml", TestSettings.LineRules).Problems;

        // Assert: only the lines inside the range are suppressed
        Assert.Equal([1, 5, 6, 9, 10], problems.Select(p => p.Line));
    }

    /// <summary>
    ///     Validates that problems of several files are in file order and, within a file, ordered by line,
    ///     column, and rule, with every field of each problem.
    /// </summary>
    [Fact]
    public async Task LintingSubsystem_ProblemsOfSeveralFiles_AreOrderedWithCompleteFields()
    {
        // Arrange: two files that each have two problems at the same position, and one file after them
        using var temp = new TempDirectory();
        var tied = "k: " + new string('x', 77) + " \n";
        temp.WriteFile("b.yaml", tied);
        temp.WriteFile("a.yaml", tied);
        temp.WriteFile("c.yaml", "c: 1 \n");

        // Act: lint the directory
        var result = await YamlLinter.LintFilesAsync(
            new LintFilesRequest { Settings = TestSettings.LineRules, WorkingDirectory = temp.Path },
            TestContext.Current.CancellationToken);

        // Assert: files in ordinal order; line-length before trailing-spaces at the same line and column
        Assert.Equal(
            [
                new LintProblem("a.yaml", 1, 81, RuleLevel.Error, "line-length", "line too long (81 > 80 characters)", false),
                new LintProblem("a.yaml", 1, 81, RuleLevel.Error, "trailing-spaces", "trailing spaces", true),
                new LintProblem("b.yaml", 1, 81, RuleLevel.Error, "line-length", "line too long (81 > 80 characters)", false),
                new LintProblem("b.yaml", 1, 81, RuleLevel.Error, "trailing-spaces", "trailing spaces", true),
                new LintProblem("c.yaml", 1, 5, RuleLevel.Error, "trailing-spaces", "trailing spaces", true)
            ],
            result.Problems);
    }

    /// <summary>
    ///     Validates that the lists of a result cannot be changed by a consumer, also through a cast.
    /// </summary>
    [Fact]
    public void LintingSubsystem_Result_ListsCannotBeChanged()
    {
        // Arrange: a result with a problem
        var result = YamlLinter.LintText("a: 1 \n", "a.yaml", TestSettings.LineRules);

        // Act: try to change the lists through their collection interfaces
        var problems = (ICollection<LintProblem>)result.Problems;
        var failures = (ICollection<FileFailure>)result.Failures;

        // Assert: both refuse and the result is unchanged
        Assert.Multiple(
            () => Assert.Throws<NotSupportedException>(() => problems.Clear()),
            () => Assert.Throws<NotSupportedException>(() => failures.Add(new FileFailure("x", "y"))),
            () => Assert.Single(result.Problems),
            () => Assert.Empty(result.Failures));
    }

    /// <summary>
    ///     Validates that a canceled token stops the run.
    /// </summary>
    [Fact]
    public async Task LintingSubsystem_CanceledToken_ThrowsOperationCanceledException()
    {
        // Arrange: a file and a canceled token
        using var temp = new TempDirectory();
        temp.WriteFile("a.yaml", "a: 1\n");
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        // Act and assert: the run is canceled
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => YamlLinter.LintFilesAsync(
            new LintFilesRequest { Settings = YamlLintSettings.Default, WorkingDirectory = temp.Path },
            source.Token));
    }
}
