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
        ["trailing-spaces"] = "a: 1 \n",
        ["line-length"] = "a: " + new string('x', 40) + " " + new string('y', 40) + "\n",
        ["new-line-at-end-of-file"] = "a: 1",
        ["new-lines"] = "a: 1\r\n",
        ["empty-lines"] = "a: 1\n\n\n\nb: 2\n"
    };

    /// <summary>
    ///     Validates that every implemented rule reports through the engine.
    /// </summary>
    [Fact]
    public void LintingSubsystem_ImplementedRules_EachReportsThroughEngine()
    {
        // Arrange: a sample for every implemented rule and the default settings
        var implemented = RuleCatalog.ImplementedRuleIds;

        // Act: lint each sample
        var reported = implemented.ToDictionary(
            id => id,
            id => YamlLinter.LintText(ViolationSamples[id], "a.yaml", YamlLintSettings.Default).Problems.Select(p => p.RuleId).ToList());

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
        var problems = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems;

        // Assert: the line rules report and the syntax error is reported, all in order
        Assert.Equal(
            [(2, "trailing-spaces"), (3, "syntax"), (3, "new-line-at-end-of-file")],
            problems.Select(p => (p.Line, p.RuleId)));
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
            .Select(text => YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems)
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
                new LintProblem("a.yaml", 1, 5, RuleLevel.Error, "trailing-spaces", "trailing spaces"),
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
                Settings = YamlLintSettings.Default,
                WorkingDirectory = temp.Path,
                Paths = ["missing.yaml", "binary.yaml", "bad.yaml"]
            },
            TestContext.Current.CancellationToken);

        // Assert: two failures, one checked file, one problem
        Assert.Multiple(
            () => Assert.Equal(["missing.yaml", "binary.yaml"], result.Failures.Select(f => f.Path)),
            () => Assert.Equal(1, result.FilesChecked),
            () => Assert.Equal(["bad.yaml"], result.Problems.Select(p => p.FilePath)));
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
