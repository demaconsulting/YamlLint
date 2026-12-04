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

using System.Reflection;
using System.Runtime.Versioning;
using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Fixing;
using DemaConsulting.YamlLint.Linting;
using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests;

/// <summary>
///     System-level tests for the YamlLint library.
/// </summary>
/// <remarks>
///     The package tests load the compiled assembly by name and verify the package-level properties that
///     every release of the library must retain: its identity, its metadata, its target framework, its
///     trim compatibility, and its independence from the tool. The functional tests use only the public
///     API, the way an application that embeds the library does: they load configuration, lint texts and
///     files, and check the problems and failures that come back.
/// </remarks>
public class YamlLintTests
{
    /// <summary>
    ///     A line with a trailing space, which the default settings report as one problem.
    /// </summary>
    private static readonly string TrailingSpaceLine = "a: 1" + Yaml.Spaces(1);

    /// <summary>
    ///     The simple name of the YamlLint library assembly, which is also its NuGet package ID.
    /// </summary>
    private const string LibraryAssemblyName = "DemaConsulting.YamlLint";

    /// <summary>
    ///     Loads the YamlLint library assembly by name.
    /// </summary>
    /// <returns>The loaded YamlLint library assembly.</returns>
    private static Assembly LoadLibrary() => Assembly.Load(new AssemblyName(LibraryAssemblyName));

    /// <summary>
    ///     Test that the library assembly loads and carries the NuGet package name.
    /// </summary>
    [Fact]
    public void YamlLint_Assembly_Loaded_HasPackageName()
    {
        // Arrange: no setup required; the library is referenced by this test project

        // Act: load the library assembly by its package name
        var assembly = LoadLibrary();

        // Assert: the loaded assembly carries the package name
        Assert.Equal(LibraryAssemblyName, assembly.GetName().Name);
    }

    /// <summary>
    ///     Test that the library assembly carries the package product and company metadata.
    /// </summary>
    [Fact]
    public void YamlLint_Assembly_Loaded_HasPackageMetadata()
    {
        // Arrange: load the library assembly
        var assembly = LoadLibrary();

        // Act: read the product and company metadata attributes
        var product = assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product;
        var company = assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company;

        // Assert: the metadata identifies the package and its publisher
        Assert.Multiple(
            () => Assert.Equal(LibraryAssemblyName, product),
            () => Assert.Equal("DEMA Consulting", company));
    }

    /// <summary>
    ///     Test that the library assembly loaded by the test run targets the runtime the test runs on,
    ///     so each target framework run proves the library build for that runtime.
    /// </summary>
    [Fact]
    public void YamlLint_Assembly_Loaded_TargetsRunningRuntime()
    {
        // Arrange: load the library assembly
        var assembly = LoadLibrary();

        // Act: read the target framework the assembly was compiled for
        var framework = assembly.GetCustomAttribute<TargetFrameworkAttribute>()?.FrameworkName;

        // Assert: the assembly targets the major .NET version the test is running on
        Assert.Equal($".NETCoreApp,Version=v{Environment.Version.Major}.0", framework);
    }

    /// <summary>
    ///     Test that the library assembly is marked trimmable, as emitted when the project enables
    ///     the trim and Native AOT compatibility analyzers.
    /// </summary>
    [Fact]
    public void YamlLint_Assembly_Loaded_IsMarkedTrimCompatible()
    {
        // Arrange: load the library assembly
        var assembly = LoadLibrary();

        // Act: read the assembly metadata that marks the assembly as trimmable
        var trimmable = assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(attribute => attribute.Key == "IsTrimmable")?.Value;

        // Assert: the assembly declares itself trimmable
        Assert.Equal("True", trimmable);
    }

    /// <summary>
    ///     Test that the library assembly does not reference the YamlLint tool.
    /// </summary>
    [Fact]
    public void YamlLint_Assembly_Loaded_DoesNotReferenceTool()
    {
        // Arrange: load the library assembly
        var assembly = LoadLibrary();

        // Act: list the names of every assembly the library references
        var references = assembly.GetReferencedAssemblies().Select(reference => reference.Name);

        // Assert: the library never depends on the tool, keeping the tool a thin front-end
        Assert.DoesNotContain("DemaConsulting.YamlLint.Tool", references);
    }

    /// <summary>
    ///     Test that a yamllint-format configuration file loads into settings that control the rules.
    /// </summary>
    [Fact]
    public async Task YamlLint_Configuration_YamllintFile_LoadsSettings()
    {
        // Arrange: a configuration file that extends the default configuration and changes a rule
        using var temp = new TempDirectory();
        var path = temp.WriteFile(
            ".yamllint.yaml",
            Yaml.Lines("extends: default", "rules:", "  line-length:", "    max: 120", "    level: warning", "  empty-lines: disable"));

        // Act: load the file
        var result = await SettingsLoader.LoadFileAsync(path, TestContext.Current.CancellationToken);

        // Assert: the settings hold the changed and the inherited rules
        Assert.True(result.Succeeded, string.Join(Environment.NewLine, result.Diagnostics));
        var settings = result.Settings!;
        Assert.Multiple(
            () => Assert.Equal(RuleLevel.Warning, settings.GetRule("line-length").Level),
            () => Assert.True(settings.GetRule("line-length").Options["max"].TryGetInteger(out var max) && max == 120),
            () => Assert.False(settings.GetRule("empty-lines").Enabled),
            () => Assert.True(settings.GetRule("trailing-spaces").Enabled));
    }

    /// <summary>
    ///     Test that an invalid configuration reports every error with its file, line, and column.
    /// </summary>
    [Fact]
    public void YamlLint_Configuration_InvalidFile_ReportsPositionedErrors()
    {
        // Arrange: a configuration with an unknown rule and an invalid option value
        var yaml = Yaml.Lines("rules:", "  no-such-rule: enable", "  line-length:", "    max: wide");

        // Act: parse the configuration
        var result = SettingsLoader.Parse(yaml, "config.yaml");

        // Assert: both errors are reported with their positions and no settings are produced
        Assert.Multiple(
            () => Assert.False(result.Succeeded),
            () => Assert.Null(result.Settings),
            () => Assert.Equal(2, result.Diagnostics.Count),
            () => Assert.All(result.Diagnostics, d => Assert.True(d.Line >= 1 && d.Column >= 1 && d.FilePath == "config.yaml")));
    }

    /// <summary>
    ///     Test that settings that are built and changed in code control what is linted.
    /// </summary>
    [Fact]
    public void YamlLint_Settings_BuiltInCode_ControlLinting()
    {
        // Arrange: settings with only trailing-spaces enabled, as a warning, and a text that also has a long line
        var settings = new YamlLintSettings().WithRule("trailing-spaces", RuleSettings.Enable(RuleLevel.Warning));
        var text = Yaml.Lines(TrailingSpaceLine, "b: " + new string('x', 40) + " " + new string('y', 40));

        // Act: lint the text
        var result = YamlLinter.LintText(text, "a.yaml", settings);

        // Assert: only the enabled rule reports, at the level that the settings give
        Assert.Equal(
            [("trailing-spaces", RuleLevel.Warning)],
            result.Problems.Select(p => (p.RuleId, p.Level)));
    }

    /// <summary>
    ///     Test that linting a directory selects the YAML files and honors the ignore patterns.
    /// </summary>
    [Fact]
    public async Task YamlLint_Lint_Directory_SelectsYamlFilesAndHonorsIgnore()
    {
        // Arrange: YAML files at several depths, a generated folder that the settings ignore, and a text file
        using var temp = new TempDirectory();
        temp.WriteFile("b.yaml", TrailingSpaceLine + "\n");
        temp.WriteFile(".github/workflows/ci.yml", TrailingSpaceLine + "\n");
        temp.WriteFile("generated/skip.yaml", TrailingSpaceLine + "\n");
        temp.WriteFile("notes.txt", TrailingSpaceLine + "\n");
        var settings = TestSettings.LineRules with { Ignore = IgnorePatternSet.Parse("generated/") };

        // Act: lint the working directory
        var result = await YamlLinter.LintFilesAsync(
            new LintFilesRequest { Settings = settings, WorkingDirectory = temp.Path },
            TestContext.Current.CancellationToken);

        // Assert: the hidden folder is linted, the ignored folder and the text file are not
        Assert.Equal([".github/workflows/ci.yml", "b.yaml"], result.Problems.Select(p => p.FilePath));
    }

    /// <summary>
    ///     Test that violations of each implemented line rule are reported.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_LineRuleViolations_ReportsProblems()
    {
        // Arrange: a text that violates all five implemented line rules
        var text = "a: 1 \r\n\r\n\r\n\r\nb: " + new string('x', 40) + " " + new string('y', 40);

        // Act: lint with the default settings without the rules that read the tokens
        var problems = YamlLinter.LintText(text, "a.yaml", TestSettings.LineRules).Problems;

        // Assert: each line rule reports
        Assert.Equal(
            ["empty-lines", "line-length", "new-line-at-end-of-file", "new-lines", "trailing-spaces"],
            problems.Select(p => p.RuleId).Distinct().Order(StringComparer.Ordinal));
    }

    /// <summary>
    ///     Test that invalid YAML is reported as a syntax problem with a position.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_InvalidYaml_ReportsSyntaxProblem()
    {
        // Arrange: a mapping with a wrongly indented key, after a document start marker
        var text = Yaml.Lines("---", "a:", "  b: 1", " c: 2");

        // Act: lint with the default settings
        var problems = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems;

        // Assert: the syntax problem is an error at the position of the bad indentation
        var problem = Assert.Single(problems);
        Assert.Multiple(
            () => Assert.Equal("syntax", problem.RuleId),
            () => Assert.Equal(RuleLevel.Error, problem.Level),
            () => Assert.Equal((4, 2), (problem.Line, problem.Column)));
    }

    /// <summary>
    ///     Test that YAML which yamllint rejects but a YAML 1.2 reader accepts is reported as a syntax problem.
    /// </summary>
    [Theory]
    [InlineData("[ots]\t\n", 1, 6)]
    [InlineData("---\nscalar\n...\nkey: value\n", 4, 1)]
    public void YamlLint_Lint_TextThatYamllintRejects_ReportsSyntaxProblem(string text, int line, int column)
    {
        // Arrange: the two texts of the bug report

        // Act: lint with the default settings
        var problems = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems;

        // Assert: one of the problems is the syntax error at the position that yamllint reports
        var problem = Assert.Single(problems, p => p.RuleId == "syntax");
        Assert.Multiple(
            () => Assert.Equal(RuleLevel.Error, problem.Level),
            () => Assert.Equal((line, column), (problem.Line, problem.Column)));
    }

    /// <summary>
    ///     Test that directive comments suppress problems.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_DirectiveComments_SuppressProblems()
    {
        // Arrange: trailing spaces that a disable-line comment, a disabled range, and a trailing comment cover, and one that nothing covers
        var text = Yaml.Lines(
            "# yamllint disable-line rule:trailing-spaces",
            TrailingSpaceLine,
            "# yamllint disable rule:trailing-spaces",
            TrailingSpaceLine,
            "# yamllint enable rule:trailing-spaces",
            "b: 2  # yamllint disable-line rule:trailing-spaces" + Yaml.Spaces(1),
            TrailingSpaceLine);

        // Act: lint with the default settings without the rules that read the tokens
        var problems = YamlLinter.LintText(text, "a.yaml", TestSettings.LineRules).Problems;

        // Assert: only the uncovered line is reported
        Assert.Equal([7], problems.Select(p => p.Line));
    }

    /// <summary>
    ///     Test that rule levels and disabled rules from the settings are honored.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_RuleLevelsAndDisable_AreHonored()
    {
        // Arrange: relaxed settings (line-length is a warning) with trailing-spaces disabled
        var settings = YamlLintSettings.Relaxed.WithRule("trailing-spaces", RuleSettings.Disable());
        var text = Yaml.Lines(TrailingSpaceLine, "b: " + new string('x', 40) + " " + new string('y', 40));

        // Act: lint
        var result = YamlLinter.LintText(text, "a.yaml", settings);

        // Assert: only the long line is reported, as a warning
        Assert.Multiple(
            () => Assert.Equal([("line-length", RuleLevel.Warning)], result.Problems.Select(p => (p.RuleId, p.Level))),
            () => Assert.Equal(0, result.ErrorCount),
            () => Assert.Equal(1, result.WarningCount));
    }

    /// <summary>
    ///     Test that a problem carries file, location, level, rule, and message, in a deterministic order.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_Problem_CarriesLocationLevelRuleAndMessage()
    {
        // Arrange: a document whose last line has trailing spaces and no final line feed
        var text = Yaml.LinesWithoutFinalNewline("a: 1", "b: 2" + Yaml.Spaces(2));

        // Act: lint twice
        var first = YamlLinter.LintText(text, "dir/a.yaml", TestSettings.LineRules).Problems;
        var second = YamlLinter.LintText(text, "dir/a.yaml", TestSettings.LineRules).Problems;

        // Assert: every field is set and the order is the same in both runs
        Assert.Multiple(
            () => Assert.Equal(
                [
                    new LintProblem("dir/a.yaml", 2, 5, RuleLevel.Error, "trailing-spaces", "trailing spaces", true),
                    new LintProblem("dir/a.yaml", 2, 7, RuleLevel.Error, "new-line-at-end-of-file", "no new line character at the end of file", true)
                ],
                first),
            () => Assert.Equal(first, second));
    }

    /// <summary>
    ///     Test that missing and invalid files are reported as failures without stopping the run.
    /// </summary>
    [Fact]
    public async Task YamlLint_LintFiles_MissingAndInvalidFiles_ReportFailures()
    {
        // Arrange: a missing path, a file that is not text, and a file with a problem
        using var temp = new TempDirectory();
        await File.WriteAllBytesAsync(temp.Combine("binary.yaml"), [0x80, 0x81, 0x0A], TestContext.Current.CancellationToken);
        temp.WriteFile("bad.yaml", TrailingSpaceLine + "\n");

        // Act: lint all three
        var result = await YamlLinter.LintFilesAsync(
            new LintFilesRequest
            {
                Settings = TestSettings.LineRules,
                WorkingDirectory = temp.Path,
                Paths = ["missing.yaml", "binary.yaml", "bad.yaml"]
            },
            TestContext.Current.CancellationToken);

        // Assert: two failures with messages, one checked file with its problem
        Assert.Multiple(
            () => Assert.Equal(["missing.yaml", "binary.yaml"], result.Failures.Select(f => f.Path)),
            () => Assert.All(result.Failures, f => Assert.False(string.IsNullOrWhiteSpace(f.Message))),
            () => Assert.Equal(1, result.FilesChecked),
            () => Assert.Equal(["bad.yaml"], result.Problems.Select(p => p.FilePath)));
    }

    /// <summary>
    ///     Test that inline configuration data, as a preset name or as YAML text, loads into settings, and that
    ///     invalid inline data reports positioned errors.
    /// </summary>
    [Fact]
    public void YamlLint_Configuration_InlineData_LoadsPresetAndTextOrReportsErrors()
    {
        // Arrange: a preset name, YAML text, and invalid YAML text as inline configuration data
        var text = Yaml.Lines("extends: default", "rules:", "  line-length:", "    max: 20");
        var invalid = Yaml.Lines("rules:", "  no-such-rule: enable");

        // Act: load each
        var preset = SettingsLoader.ParseConfigData("relaxed");
        var fromText = SettingsLoader.ParseConfigData(text);
        var fromInvalid = SettingsLoader.ParseConfigData(invalid);

        // Assert: the preset and the text give settings, the invalid text gives positioned errors only
        Assert.Multiple(
            () => Assert.True(preset.Succeeded),
            () => Assert.Equal(RuleLevel.Warning, preset.Settings!.GetRule("line-length").Level),
            () => Assert.True(fromText.Succeeded),
            () => Assert.True(fromText.Settings!.GetRule("line-length").Options["max"].TryGetInteger(out var max) && max == 20),
            () => Assert.False(fromInvalid.Succeeded),
            () => Assert.Null(fromInvalid.Settings),
            () => Assert.NotEmpty(fromInvalid.Diagnostics),
            () => Assert.All(fromInvalid.Diagnostics, d => Assert.True(d.Line >= 1 && d.Column >= 1)));
    }

    /// <summary>
    ///     Test that the resolver applies the precedence explicit file, explicit data, nearest file.
    /// </summary>
    [Fact]
    public async Task YamlLint_Configuration_Resolver_AppliesPrecedence()
    {
        // Arrange: a project configuration file that disables trailing-spaces, a nested folder, and an explicit file
        using var temp = new TempDirectory();
        var nearest = temp.WriteFile(".yamllint.yaml", Yaml.Lines("extends: default", "rules:", "  trailing-spaces: disable"));
        var explicitFile = temp.WriteFile(
            "explicit.yaml",
            Yaml.Lines("extends: default", "rules:", "  line-length:", "    max: 10"));
        var nested = temp.CreateDirectory("sub/folder");
        var token = TestContext.Current.CancellationToken;

        // Act: resolve with nothing explicit from a nested folder, with data, and with a file and data
        var searched = await SettingsResolver.ResolveAsync(nested, cancellationToken: token);
        var withData = await SettingsResolver.ResolveAsync(temp.Path, configData: "relaxed", cancellationToken: token);
        var withFile = await SettingsResolver.ResolveAsync(temp.Path, explicitFile, "relaxed", token);
        var withBadData = await SettingsResolver.ResolveAsync(temp.Path, configData: "rules: [", cancellationToken: token);

        // Assert: the nearest file is found in a parent folder, data beats the nearest file, and the file beats data
        Assert.Multiple(
            () => Assert.True(searched.Succeeded),
            () => Assert.Equal(Path.GetFullPath(nearest), Path.GetFullPath(searched.ConfigFile!)),
            () => Assert.Equal(temp.Path, searched.SettingsRoot),
            () => Assert.False(searched.Settings!.GetRule("trailing-spaces").Enabled),
            () => Assert.True(withData.Succeeded),
            () => Assert.Null(withData.ConfigFile),
            () => Assert.True(withData.Settings!.GetRule("trailing-spaces").Enabled),
            () => Assert.Equal(RuleLevel.Warning, withData.Settings!.GetRule("line-length").Level),
            () => Assert.True(withFile.Succeeded),
            () => Assert.Equal(explicitFile, withFile.ConfigFile),
            () => Assert.True(withFile.Settings!.GetRule("line-length").Options["max"].TryGetInteger(out var max) && max == 10),
            () => Assert.False(withBadData.Succeeded),
            () => Assert.All(withBadData.Diagnostics, d => Assert.Equal("<config-data>", d.FilePath)));
    }

    /// <summary>
    ///     Test that settings shared between threads give every thread the same problems as a sequential run.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_SharedSettings_ConcurrentUse_GivesIdenticalResults()
    {
        // Arrange: one settings instance shared by all threads and the problems of a sequential run
        var settings = YamlLintSettings.Default.WithRule("line-length", RuleSettings.Enable(RuleLevel.Warning, ("max", OptionValue.Integer(30))));
        var text = Yaml.Lines(TrailingSpaceLine, "b: " + new string('x', 40), "c: 3" + Yaml.Spaces(2));
        var expected = YamlLinter.LintText(text, "a.yaml", settings).Problems.ToList();
        var results = new List<LintProblem>[200];

        // Act: lint the same text from many threads with the shared settings
        Parallel.For(
            0,
            results.Length,
            new ParallelOptions { MaxDegreeOfParallelism = 16 },
            index => results[index] = [.. YamlLinter.LintText(text, "a.yaml", settings).Problems]);

        // Assert: the sequential run found problems, and every concurrent run found the same ones
        Assert.NotEmpty(expected);
        Assert.All(results, problems => Assert.Equal(expected, problems));
    }

    /// <summary>
    ///     Test that a syntax error and a line-rule violation in one file are both reported.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_SyntaxErrorAndLineRule_ReportsBoth()
    {
        // Arrange: a wrongly indented key (syntax) on a line that also has trailing spaces (line rule), after a
        // document start marker
        var text = Yaml.Lines("---", "a:", "  b: 1", " c: 2" + Yaml.Spaces(1));

        // Act: lint with the default settings
        var problems = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems;

        // Assert: both the syntax problem and the line-rule problem are returned, in line and column order
        Assert.Equal(
            [("syntax", 4, 2), ("trailing-spaces", 4, 6)],
            problems.Select(p => (p.RuleId, p.Line, p.Column)));
    }

    /// <summary>
    ///     Test that a whole-file directive suppresses the problems of the rules.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_DisableFileDirective_SuppressesRuleProblems()
    {
        // Arrange: valid YAML with a trailing space and a long line, preceded by a disable-file directive
        var body = new[] { TrailingSpaceLine, "b: " + new string('x', 40) + " " + new string('y', 40) };
        var withDirective = Yaml.Lines(["# yamllint disable-file", .. body]);
        var withoutDirective = Yaml.Lines(body);

        // Act: lint both with the default settings without the rules that read the tokens
        var suppressed = YamlLinter.LintText(withDirective, "a.yaml", TestSettings.LineRules).Problems;
        var reported = YamlLinter.LintText(withoutDirective, "a.yaml", TestSettings.LineRules).Problems;

        // Assert: the same text reports problems without the directive and none with it
        Assert.Multiple(
            () => Assert.NotEmpty(reported),
            () => Assert.Empty(suppressed));
    }

    /// <summary>
    ///     Test that a file whose first line is the disable-file directive is skipped entirely, syntax included.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_DisableFileDirective_SkipsSyntaxCheck()
    {
        // Arrange: invalid YAML (a wrongly indented key) after a first-line disable-file directive
        var invalid = Yaml.Lines("# yamllint disable-file", "a:", "  b: 1", " c: 2");
        var withoutDirective = Yaml.Lines("a:", "  b: 1", " c: 2");

        // Act: lint both with the default settings without the rules that read the tokens
        var skipped = YamlLinter.LintText(invalid, "a.yaml", TestSettings.LineRules).Problems;
        var reported = YamlLinter.LintText(withoutDirective, "a.yaml", TestSettings.LineRules).Problems;

        // Assert: the syntax problem is reported without the directive and nothing is reported with it
        Assert.Multiple(
            () => Assert.Equal("syntax", Assert.Single(reported).RuleId),
            () => Assert.Empty(skipped));
    }

    /// <summary>
    ///     Test that the ignore patterns of a rule skip the files they name for that rule only.
    /// </summary>
    [Fact]
    public async Task YamlLint_Lint_RuleIgnorePatterns_SkipNamedFilesForThatRule()
    {
        // Arrange: two files with a trailing space, and a rule that ignores one of them
        using var temp = new TempDirectory();
        temp.WriteFile("skip.yaml", TrailingSpaceLine + "\n");
        temp.WriteFile("keep.yaml", TrailingSpaceLine + "\n");
        var settings = TestSettings.LineRules.WithRule(
            "trailing-spaces",
            RuleSettings.Enable() with { Ignore = IgnorePatternSet.Parse("skip.yaml") });

        // Act: lint the directory
        var result = await YamlLinter.LintFilesAsync(
            new LintFilesRequest { Settings = settings, WorkingDirectory = temp.Path, SettingsRoot = temp.Path },
            TestContext.Current.CancellationToken);

        // Assert: both files are checked, but only the file that is not ignored reports the rule
        Assert.Multiple(
            () => Assert.Equal(2, result.FilesChecked),
            () => Assert.Equal(["keep.yaml"], result.Problems.Select(p => p.FilePath)),
            () => Assert.All(result.Problems, p => Assert.Equal("trailing-spaces", p.RuleId)));
    }

    /// <summary>
    ///     Test that every implemented rule and the syntax check report the yamllint message at the yamllint
    ///     position.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_EachRule_ReportsMessageAndLocation()
    {
        // Arrange: one text per rule, each violating only that rule; the line rules use the default settings
        // without the rules that read the tokens, and the two document marker rules the default settings with
        // document-end turned on, which the default settings leave off
        var settings = TestSettings.LineRules;
        var markerSettings = YamlLintSettings.Default.WithRule("document-end", RuleSettings.Enable(RuleLevel.Warning));
        var longLine = "b: " + new string('x', 40) + " " + new string('y', 40);

        // Act: lint each text
        var trailing = YamlLinter.LintText(Yaml.Lines("a: 1", "b: 2" + Yaml.Spaces(2)), "t.yaml", settings).Problems;
        var length = YamlLinter.LintText(Yaml.Lines("a: 1", longLine), "l.yaml", settings).Problems;
        var noNewLine = YamlLinter.LintText(Yaml.LinesWithoutFinalNewline("a: 1", "b: 2"), "n.yaml", settings).Problems;
        var wrongNewLine = YamlLinter.LintText(Yaml.LinesCrlf("a: 1", "b: 2"), "w.yaml", settings).Problems;
        var emptyLines = YamlLinter.LintText(Yaml.Lines("a: 1", "", "", "", "b: 2"), "e.yaml", settings).Problems;
        var syntax = YamlLinter.LintText(Yaml.Lines("a:", "  b: 1", " c: 2"), "s.yaml", settings).Problems;
        var noStart = YamlLinter.LintText(Yaml.Lines("a: 1", "..."), "ds.yaml", markerSettings).Problems;
        var noEnd = YamlLinter.LintText(Yaml.Lines("---", "a: 1"), "de.yaml", markerSettings).Problems;

        // Assert: complete problems, with file, position, level, rule, and message
        Assert.Multiple(
            () => Assert.Equal([new LintProblem("t.yaml", 2, 5, RuleLevel.Error, "trailing-spaces", "trailing spaces", true)], trailing),
            () => Assert.Equal([new LintProblem("l.yaml", 2, 81, RuleLevel.Error, "line-length", "line too long (84 > 80 characters)", true)], length),
            () => Assert.Equal([new LintProblem("n.yaml", 2, 5, RuleLevel.Error, "new-line-at-end-of-file", "no new line character at the end of file", true)], noNewLine),
            () => Assert.Equal(
                [new LintProblem("w.yaml", 1, 5, RuleLevel.Error, "new-lines", "wrong new line character: expected \\n", true)],
                wrongNewLine),
            () => Assert.Equal([new LintProblem("e.yaml", 4, 1, RuleLevel.Error, "empty-lines", "too many blank lines (3 > 2)", true)], emptyLines),
            () => Assert.Equal([new LintProblem("ds.yaml", 1, 1, RuleLevel.Warning, "document-start", "missing document start \"---\"", true)], noStart),
            () => Assert.Equal([new LintProblem("de.yaml", 2, 1, RuleLevel.Warning, "document-end", "missing document end \"...\"", true)], noEnd),
            () => Assert.Equal(("s.yaml", 3, 2, RuleLevel.Error, "syntax"), (syntax[0].FilePath, syntax[0].Line, syntax[0].Column, syntax[0].Level, syntax[0].RuleId)),
            () => Assert.False(string.IsNullOrWhiteSpace(syntax[0].Message)));
    }

    /// <summary>
    ///     Test that a canceled token stops linting files.
    /// </summary>
    [Fact]
    public async Task YamlLint_LintFiles_CanceledToken_ThrowsOperationCanceled()
    {
        // Arrange: a file and a token that is already canceled
        using var temp = new TempDirectory();
        temp.WriteFile("a.yaml", "a: 1\n");
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        // Act and assert: linting is canceled
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => YamlLinter.LintFilesAsync(
            new LintFilesRequest { Settings = YamlLintSettings.Default, WorkingDirectory = temp.Path },
            source.Token));
    }

    /// <summary>
    ///     Test that the document marker rules report a missing and a forbidden marker with the yamllint message at
    ///     the yamllint position.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_TokenRuleViolations_ReportsProblems()
    {
        // Arrange: a first document without a start marker followed by a second one, and the marker rules
        // required in one set of settings and forbidden in another
        var required = new YamlLintSettings()
            .WithRule("document-start", RuleSettings.Enable(RuleLevel.Warning))
            .WithRule("document-end", RuleSettings.Enable(RuleLevel.Error));
        var forbidden = new YamlLintSettings()
            .WithRule("document-start", RuleSettings.Enable(RuleLevel.Warning, ("present", OptionValue.Boolean(false))))
            .WithRule("document-end", RuleSettings.Enable(RuleLevel.Error, ("present", OptionValue.Boolean(false))));
        var missing = Yaml.Lines("a: 1", "---", "b: 2");
        var present = Yaml.Lines("---", "a: 1", "...", "---", "b: 2", "...");

        // Act: lint the texts
        var missingProblems = YamlLinter.LintText(missing, "m.yaml", required).Problems;
        var forbiddenProblems = YamlLinter.LintText(present, "f.yaml", forbidden).Problems;

        // Assert: the messages, positions, and levels of yamllint
        Assert.Multiple(
            () => Assert.Equal(
                [
                    new LintProblem("m.yaml", 1, 1, RuleLevel.Warning, "document-start", "missing document start \"---\"", true),
                    new LintProblem("m.yaml", 2, 1, RuleLevel.Error, "document-end", "missing document end \"...\"", true),
                    new LintProblem("m.yaml", 3, 1, RuleLevel.Error, "document-end", "missing document end \"...\"", true)
                ],
                missingProblems),
            () => Assert.Equal(
                [
                    new LintProblem("f.yaml", 1, 1, RuleLevel.Warning, "document-start", "found forbidden document start \"---\"", true),
                    new LintProblem("f.yaml", 3, 1, RuleLevel.Error, "document-end", "found forbidden document end \"...\"", true),
                    new LintProblem("f.yaml", 4, 1, RuleLevel.Warning, "document-start", "found forbidden document start \"---\"", true),
                    new LintProblem("f.yaml", 6, 1, RuleLevel.Error, "document-end", "found forbidden document end \"...\"", true)
                ],
                forbiddenProblems));
    }

    /// <summary>
    ///     Test that the token-based rules check the part of a file before a syntax error, and that the syntax
    ///     problem is reported with them.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_TokenRulesOnInvalidYaml_ReportsSyntaxAndEarlierProblems()
    {
        // Arrange: a document without a start marker whose last line has a quoted scalar that is never closed
        var text = Yaml.Lines("a: 1", "b: 'x");

        // Act: lint with the default settings
        var problems = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems;

        // Assert: the missing marker before the error and the syntax problem are both returned, in order
        Assert.Equal(
            [("document-start", 1, 1, RuleLevel.Warning), ("syntax", 2, 4, RuleLevel.Error)],
            problems.Select(p => (p.RuleId, p.Line, p.Column, p.Level)));
    }

    /// <summary>
    ///     Test that directive comments suppress the problems of the token-based rules.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_TokenRulesAndDirectives_SuppressProblems()
    {
        // Arrange: three documents that lack the start marker, each with a directive that covers the first line
        // of content, and one that nothing covers
        var covered = new[]
        {
            Yaml.Lines("# yamllint disable-line rule:document-start", "a: 1"),
            Yaml.Lines("# yamllint disable rule:document-start", "a: 1"),
            Yaml.Lines("a: 1  # yamllint disable-line rule:document-start")
        };
        var uncovered = Yaml.Lines("# yamllint disable rule:trailing-spaces", "a: 1");

        // Act: lint all of them with the default settings
        var suppressed = covered.Select(t => YamlLinter.LintText(t, "a.yaml", YamlLintSettings.Default).Problems).ToList();
        var reported = YamlLinter.LintText(uncovered, "a.yaml", YamlLintSettings.Default).Problems;

        // Assert: the covered documents have no problem, and the other still has the missing marker
        Assert.Multiple(
            () => Assert.All(suppressed, Assert.Empty),
            () => Assert.Equal([("document-start", 2, 1)], reported.Select(p => (p.RuleId, p.Line, p.Column))));
    }

    /// <summary>
    ///     Test that the presets follow their definitions for the document marker rules: the default settings
    ///     require the start marker as a warning and leave the end marker off, and the relaxed settings leave both off.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_TokenRulePresets_FollowTheirDefinition()
    {
        // Arrange: a document without start and end markers
        var text = Yaml.Lines("a: 1");

        // Act: lint with both presets
        var byDefault = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems;
        var relaxed = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Relaxed).Problems;

        // Assert: only the default settings report, a warning from document-start
        Assert.Multiple(
            () => Assert.Equal([("document-start", RuleLevel.Warning)], byDefault.Select(p => (p.RuleId, p.Level))),
            () => Assert.Empty(relaxed));
    }

    /// <summary>
    ///     Test that the spacing rules report spaces around colons, commas, and hyphens with the yamllint
    ///     message at the yamllint position, at the level of the default settings.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_SpacingRuleViolations_ReportsProblems()
    {
        // Arrange: a document with spaces before a colon, a flow sequence without a space after a comma, and a
        // list entry with too many spaces after its hyphen
        var text = Yaml.Lines("---", "a  : 1", "b: [x,y]", "c:", "  -   z");

        // Act: lint with the default settings
        var problems = YamlLinter.LintText(text, "s.yaml", YamlLintSettings.Default).Problems;

        // Assert: the messages, positions, and levels of yamllint, in order
        Assert.Equal(
            [
                new LintProblem("s.yaml", 2, 3, RuleLevel.Error, "colons", "too many spaces before colon", true),
                new LintProblem("s.yaml", 3, 7, RuleLevel.Error, "commas", "too few spaces after comma", true),
                new LintProblem("s.yaml", 5, 6, RuleLevel.Error, "hyphens", "too many spaces after hyphen", true)
            ],
            problems);
    }

    /// <summary>
    ///     Test that the presets follow their definitions for the spacing rules: the default settings report
    ///     them as errors with the default limits, and the relaxed settings as warnings with the same limits.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_SpacingRulePresets_FollowTheirDefinition()
    {
        // Arrange: a document that violates the colons, commas, and hyphens rules once each
        var text = Yaml.Lines("---", "a  : 1", "b: [x,y]", "c:", "  -   z");

        // Act: lint with both presets
        var byDefault = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems;
        var relaxed = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Relaxed).Problems;

        // Assert: the same three rules report in both, as errors and as warnings
        Assert.Multiple(
            () => Assert.Equal(
                [("colons", RuleLevel.Error), ("commas", RuleLevel.Error), ("hyphens", RuleLevel.Error)],
                byDefault.Select(p => (p.RuleId, p.Level))),
            () => Assert.Equal(
                [("colons", RuleLevel.Warning), ("commas", RuleLevel.Warning), ("hyphens", RuleLevel.Warning)],
                relaxed.Select(p => (p.RuleId, p.Level))));
    }

    /// <summary>
    ///     Test that the indentation rule reports lines that are not indented like their level with the yamllint
    ///     message at the yamllint position, at the level of the default settings, and that its options change what
    ///     is reported.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_IndentationRuleViolations_ReportsProblems()
    {
        // Arrange: a nested key that is indented one space too far, and settings that set 4 spaces per level
        var text = Yaml.Lines("---", "a:", "  b:", "     c: 1");
        var fourSpaces = YamlLintSettings.Default.WithRule(
            "indentation",
            RuleSettings.Enable(RuleLevel.Warning, ("spaces", OptionValue.Integer(4))));

        // Act: lint with the default settings and with the other settings
        var problems = YamlLinter.LintText(text, "i.yaml", YamlLintSettings.Default).Problems;
        var fourSpacesProblems = YamlLinter.LintText(text, "i.yaml", fourSpaces).Problems;

        // Assert: the messages, positions, and levels of yamllint
        Assert.Multiple(
            () => Assert.Equal(
                [new LintProblem("i.yaml", 4, 6, RuleLevel.Error, "indentation", "wrong indentation: expected 4 but found 5", true)],
                problems),
            () => Assert.Equal(
                [
                    new LintProblem("i.yaml", 3, 3, RuleLevel.Warning, "indentation", "wrong indentation: expected 4 but found 2", true),
                    new LintProblem("i.yaml", 4, 6, RuleLevel.Warning, "indentation", "wrong indentation: expected 6 but found 5", true)
                ],
                fourSpacesProblems));
    }

    /// <summary>
    ///     Test that the presets follow their definitions for the indentation rule: the default settings report an
    ///     error and require sequences under keys to be indented, and the relaxed settings report a warning and let the
    ///     first sequence of the file decide.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_IndentationRulePresets_FollowTheirDefinition()
    {
        // Arrange: a document in which every sequence under a key is not indented
        var text = Yaml.Lines("---", "a:", "- x", "b:", "- y");

        // Act: lint with both presets
        var byDefault = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems;
        var relaxed = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Relaxed).Problems;

        // Assert: the default settings report both sequences as errors, and the relaxed settings accept them
        Assert.Multiple(
            () => Assert.Equal(
                [
                    new LintProblem("a.yaml", 3, 1, RuleLevel.Error, "indentation", "wrong indentation: expected at least 1", true),
                    new LintProblem("a.yaml", 5, 1, RuleLevel.Error, "indentation", "wrong indentation: expected at least 1", true)
                ],
                byDefault),
            () => Assert.Empty(relaxed));
    }

    /// <summary>
    ///     Test that the rules for the values of scalars report truthy words, octal numbers, infinite values, and
    ///     empty values with the yamllint message at the yamllint position, at the level of the settings.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_ValueRuleViolations_ReportsProblems()
    {
        // Arrange: a document with a truthy word, an octal number, an infinite value, and an empty value, and
        // settings that turn on the rules that the default settings leave off
        var text = Yaml.Lines("---", "a: yes", "b: 010", "c: .inf", "d:");
        var settings = YamlLintSettings.Default
            .WithRule("octal-values", RuleSettings.Enable(RuleLevel.Error))
            .WithRule("float-values", RuleSettings.Enable(RuleLevel.Error, ("forbid-inf", OptionValue.Boolean(true))))
            .WithRule("empty-values", RuleSettings.Enable(RuleLevel.Error));

        // Act: lint with the settings
        var problems = YamlLinter.LintText(text, "v.yaml", settings).Problems;

        // Assert: the messages, positions, and levels of yamllint, in order
        Assert.Equal(
            [
                new LintProblem("v.yaml", 2, 4, RuleLevel.Warning, "truthy", "truthy value should be one of [false, true]", UnsafeFixable: true),
                new LintProblem("v.yaml", 3, 7, RuleLevel.Error, "octal-values", "forbidden implicit octal value \"010\"", UnsafeFixable: true),
                new LintProblem("v.yaml", 4, 4, RuleLevel.Error, "float-values", "forbidden infinite value \".inf\""),
                new LintProblem("v.yaml", 5, 3, RuleLevel.Error, "empty-values", "empty value in block mapping", Fixable: true)
            ],
            problems);
    }

    /// <summary>
    ///     Test that the presets follow their definitions for the rules for the values of scalars: the default
    ///     settings report truthy words as warnings and leave the other three rules off, and the relaxed settings
    ///     leave all four off.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_ValueRulePresets_FollowTheirDefinition()
    {
        // Arrange: a document that violates the truthy, octal, and empty values rules once each
        var text = Yaml.Lines("---", "a: yes", "b: 010", "c:");

        // Act: lint with both presets
        var byDefault = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems;
        var relaxed = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Relaxed).Problems;

        // Assert: only truthy reports with the default settings, and nothing with the relaxed settings
        Assert.Multiple(
            () => Assert.Equal([("truthy", RuleLevel.Warning)], byDefault.Select(p => (p.RuleId, p.Level))),
            () => Assert.Empty(relaxed));
    }

    /// <summary>
    ///     Test that the comment rules report comments with the yamllint message at the yamllint position, and that
    ///     the options change what is reported.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_CommentRuleViolations_ReportsProblems()
    {
        // Arrange: a close comment without a starting space, a comment that is indented like neither content, and
        // settings with a minimum of 4 spaces and with the starting space not required
        var text = Yaml.Lines("---", "a: 1 #c", "  # d", "b: 2  # e");
        var wider = YamlLintSettings.Default.WithRule(
            "comments",
            RuleSettings.Enable(RuleLevel.Error, ("min-spaces-from-content", OptionValue.Integer(4)), ("require-starting-space", OptionValue.Boolean(false))));

        // Act: lint with the default settings and with the other settings
        var problems = YamlLinter.LintText(text, "c.yaml", YamlLintSettings.Default).Problems;
        var widerProblems = YamlLinter.LintText(text, "c.yaml", wider).Problems;

        // Assert: the messages, positions, and levels of yamllint
        Assert.Multiple(
            () => Assert.Equal(
                [
                    new LintProblem("c.yaml", 2, 6, RuleLevel.Warning, "comments", "too few spaces before comment: expected 2", true),
                    new LintProblem("c.yaml", 2, 7, RuleLevel.Warning, "comments", "missing starting space in comment", true),
                    new LintProblem("c.yaml", 3, 3, RuleLevel.Warning, "comments-indentation", "comment not indented like content", true)
                ],
                problems),
            () => Assert.Equal(
                [
                    new LintProblem("c.yaml", 2, 6, RuleLevel.Error, "comments", "too few spaces before comment: expected 4", true),
                    new LintProblem("c.yaml", 3, 3, RuleLevel.Warning, "comments-indentation", "comment not indented like content", true),
                    new LintProblem("c.yaml", 4, 7, RuleLevel.Error, "comments", "too few spaces before comment: expected 4", true)
                ],
                widerProblems));
    }

    /// <summary>
    ///     Test that the presets follow their definitions for the comment rules: the default settings report them as
    ///     warnings, and the relaxed settings do not check comments.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_CommentRulePresets_FollowTheirDefinition()
    {
        // Arrange: a document with a close comment without a starting space, and a comment that is indented wrongly
        var text = Yaml.Lines("---", "a: 1 #c", "  # d", "b: 2");

        // Act: lint with both presets
        var byDefault = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems;
        var relaxed = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Relaxed).Problems;

        // Assert: the default settings report warnings, and the relaxed settings report nothing
        Assert.Multiple(
            () => Assert.Equal(
                [("comments", RuleLevel.Warning), ("comments", RuleLevel.Warning), ("comments-indentation", RuleLevel.Warning)],
                byDefault.Select(p => (p.RuleId, p.Level))),
            () => Assert.Empty(relaxed));
    }

    /// <summary>
    ///     Test that the flow collection rules report spaces inside braces and brackets and forbidden collections
    ///     with the yamllint message at the yamllint position.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_FlowCollectionViolations_ReportsProblems()
    {
        // Arrange: a flow mapping and a flow sequence with spaces inside, and settings that forbid flow sequences
        var text = Yaml.Lines("---", "a: { b: 1}", "c: [ d]");
        var forbidden = YamlLintSettings.Default.WithRule(
            "brackets",
            RuleSettings.Enable(RuleLevel.Warning, ("forbid", OptionValue.Boolean(true))));

        // Act: lint with the default settings and with the settings that forbid flow sequences
        var problems = YamlLinter.LintText(text, "f.yaml", YamlLintSettings.Default).Problems;
        var forbiddenProblems = YamlLinter.LintText(text, "f.yaml", forbidden).Problems;

        // Assert: the messages, positions, and levels of yamllint
        Assert.Multiple(
            () => Assert.Equal(
                [
                    new LintProblem("f.yaml", 2, 5, RuleLevel.Error, "braces", "too many spaces inside braces", true),
                    new LintProblem("f.yaml", 3, 5, RuleLevel.Error, "brackets", "too many spaces inside brackets", true)
                ],
                problems),
            () => Assert.Equal(
                [
                    new LintProblem("f.yaml", 2, 5, RuleLevel.Error, "braces", "too many spaces inside braces", true),
                    new LintProblem("f.yaml", 3, 5, RuleLevel.Warning, "brackets", "forbidden flow sequence", false)
                ],
                forbiddenProblems));
    }

    /// <summary>
    ///     Test that the presets follow their definitions for the flow collection rules: the default settings allow
    ///     no space inside, and the relaxed settings allow one and report the violation as a warning.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_FlowCollectionPresets_FollowTheirDefinition()
    {
        // Arrange: a document with one space and a document with two spaces inside a flow mapping and a flow sequence
        var one = Yaml.Lines("---", "a: { b: 1 }", "c: [ d ]");
        var two = Yaml.Lines("---", "a: {  b: 1}", "c: [d  ]");

        // Act: lint both with both presets
        var oneDefault = YamlLinter.LintText(one, "a.yaml", YamlLintSettings.Default).Problems;
        var oneRelaxed = YamlLinter.LintText(one, "a.yaml", YamlLintSettings.Relaxed).Problems;
        var twoRelaxed = YamlLinter.LintText(two, "a.yaml", YamlLintSettings.Relaxed).Problems;

        // Assert: the default settings report one space as errors, the relaxed settings accept it, and report two
        // spaces as warnings
        Assert.Multiple(
            () => Assert.Equal(
                [("braces", RuleLevel.Error), ("braces", RuleLevel.Error), ("brackets", RuleLevel.Error), ("brackets", RuleLevel.Error)],
                oneDefault.Select(p => (p.RuleId, p.Level))),
            () => Assert.Empty(oneRelaxed),
            () => Assert.Equal(
                [("braces", RuleLevel.Warning), ("brackets", RuleLevel.Warning)],
                twoRelaxed.Select(p => (p.RuleId, p.Level))));
    }

    /// <summary>
    ///     Test that a text with problems of several rules is fixed into a text that lints clean with the same settings.
    /// </summary>
    [Fact]
    public void YamlLint_Fix_ProblemsOfSeveralRules_AreFixedAndLintClean()
    {
        // Arrange: a text with trailing spaces, spacing, blank lines, a missing start marker, and a missing final line feed
        var text = Yaml.LinesWithoutFinalNewline(
            "a:" + Yaml.Spaces(3) + "1" + Yaml.Spaces(3),
            "b :" + Yaml.Spaces(2) + "[ 1 ,2 ]",
            "list:",
            "  -" + Yaml.Spaces(4) + "one",
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            "# a very long comment that goes on and on and on and on and on and on and on and on and on and on",
            "z: last");

        // Act: fix with the default settings
        var fixedFile = YamlFixer.FixText(text, "a.yaml", YamlLintSettings.Default);

        // Assert: the text lints clean, nothing was refused, and what changed is what the rules asked for
        Assert.Multiple(
            () => Assert.Empty(YamlLinter.LintText(fixedFile.FixedText, "a.yaml", YamlLintSettings.Default).Problems),
            () => Assert.Empty(fixedFile.RefusedFixes),
            () => Assert.Empty(fixedFile.RemainingProblems),
            () => Assert.StartsWith("---\na: 1\nb: [1, 2]\nlist:\n  - one\n\n\n# a very long comment", fixedFile.FixedText, StringComparison.Ordinal),
            () => Assert.EndsWith("\nz: last\n", fixedFile.FixedText, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Test that a text with truthy words, an octal number, an empty value, a repeated key, repeated anchors, keys out of
    ///     order, and unquoted strings is fixed by default only where the data stays the same under YAML 1.1 and YAML 1.2,
    ///     that the unsafe fixes then rewrite the values and the order of the keys, and that the repeated key is never fixed.
    /// </summary>
    [Fact]
    public void YamlLint_Fix_ValueKeyAndQuoteProblems_AreFixedSafelyAndWithUnsafeFixes()
    {
        // Arrange: a text with problems of the rules for values, keys, anchors, and quotes, and settings that switch the checks on
        var text = Yaml.Lines("---", "b: yes", "a: 010", "c:", "dup: 1", "dup: 2", "anchored: &x 1", "other: &x 2", "ref: *x", "q: text");
        var settings = YamlLintSettings.Default
            .WithRule("octal-values", RuleSettings.Enable(RuleLevel.Error))
            .WithRule("empty-values", RuleSettings.Enable(RuleLevel.Error))
            .WithRule("key-ordering", RuleSettings.Enable(RuleLevel.Error))
            .WithRule("anchors", RuleSettings.Enable(RuleLevel.Error, ("forbid-duplicated-anchors", OptionValue.Boolean(true))))
            .WithRule("quoted-strings", RuleSettings.Enable(RuleLevel.Error, ("quote-type", OptionValue.Text("single"))));

        // Act: fix with the settings by default, and with the unsafe fixes
        var safe = YamlFixer.FixText(text, "a.yaml", settings);
        var withUnsafe = YamlFixer.FixText(text, "a.yaml", settings, new FixOptions { UnsafeFixes = true });

        // Assert: the default run fixes the empty value, the anchor, and the quotes, and leaves the values, the order, and the repeat
        Assert.Multiple(
            () => Assert.Equal(
                Yaml.Lines("---", "b: yes", "a: 010", "c: null", "dup: 1", "dup: 2", "anchored: &x 1", "other: &x_2 2", "ref: *x_2", "q: 'text'"),
                safe.FixedText),
            () => Assert.Equal(
                ["key-duplicates", "key-ordering", "octal-values", "truthy"],
                safe.RemainingProblems.Select(p => p.RuleId).Distinct().Order(StringComparer.Ordinal)),
            () => Assert.Empty(safe.RefusedFixes));

        // Assert: the unsafe run rewrites the values and sorts the keys, and only the repeated key remains
        var remaining = Assert.Single(withUnsafe.RemainingProblems, p => p.RuleId == "key-duplicates");
        Assert.Multiple(
            () => Assert.Equal(withUnsafe.RemainingProblems, [remaining]),
            () => Assert.False(remaining.Fixable),
            () => Assert.False(remaining.UnsafeFixable),
            () => Assert.Contains("a: 8", withUnsafe.FixedText),
            () => Assert.Contains("b: true", withUnsafe.FixedText),
            () => Assert.Contains("dup: 1", withUnsafe.FixedText),
            () => Assert.Contains("dup: 2", withUnsafe.FixedText),
            () => Assert.Empty(withUnsafe.RefusedFixes));
    }

    /// <summary>
    ///     Test that a fix keeps the data that the YAML loads to: spellings that mean something in YAML 1.1, quoted values,
    ///     anchors and aliases, and the content of block scalars stay as they are.
    /// </summary>
    [Fact]
    public void YamlLint_Fix_ValuesAndStructure_AreKeptAsTheyAre()
    {
        // Arrange: values that YAML 1.1 reads as a boolean and as an octal number, a quoted value, an anchor and its alias, and a
        // block scalar with a trailing space, in a document with spacing problems around them
        var text = Yaml.Lines(
            "---",
            "flag:" + Yaml.Spaces(3) + "yes",
            "mode:" + Yaml.Spaces(2) + "010",
            "quoted: '010'",
            "base: &b {x: 1}",
            "copy:" + Yaml.Spaces(2) + "*b",
            "text: |",
            "  keep" + Yaml.Spaces(2),
            "  me");

        // Act: fix with the default settings, in which the truthy rule is off because its problems cannot be fixed yet
        var settings = YamlLintSettings.Default.WithRule("truthy", RuleSettings.Disable());
        var fixedFile = YamlFixer.FixText(text, "a.yaml", settings);

        // Assert: only the spacing changed; the block scalar with the trailing space is left as it is, and its problem remains
        Assert.Multiple(
            () => Assert.Equal(
                Yaml.Lines("---", "flag: yes", "mode: 010", "quoted: '010'", "base: &b {x: 1}", "copy: *b", "text: |", "  keep" + Yaml.Spaces(2), "  me"),
                fixedFile.FixedText),
            () => Assert.Equal([("trailing-spaces", 8, false)], fixedFile.RemainingProblems.Select(p => (p.RuleId, p.Line, p.Fixable))));
    }

    /// <summary>
    ///     Test that a fix that would change the data is refused and reported, while the other fixes are applied.
    /// </summary>
    [Fact]
    public void YamlLint_Fix_ChangeOfData_IsRefusedAndReported()
    {
        // Arrange: two documents with a trailing space, and settings that forbid the marker that separates them
        var text = Yaml.Lines("a: 1" + Yaml.Spaces(1), "---", "b: 2");
        var settings = new YamlLintSettings()
            .WithRule("trailing-spaces", RuleSettings.Enable())
            .WithRule("document-start", RuleSettings.Enable(RuleLevel.Error, ("present", OptionValue.Boolean(false))));

        // Act: fix
        var fixedFile = YamlFixer.FixText(text, "a.yaml", settings);

        // Assert: the space is fixed, the separating marker stays, and the refusal is reported with its reason
        var refused = Assert.Single(fixedFile.RefusedFixes);
        Assert.Multiple(
            () => Assert.Equal(Yaml.Lines("a: 1", "---", "b: 2"), fixedFile.FixedText),
            () => Assert.Equal("document-start", refused.RuleId),
            () => Assert.False(string.IsNullOrWhiteSpace(refused.Reason)),
            () => Assert.Equal(["document-start"], fixedFile.RemainingProblems.Select(problem => problem.RuleId)));
    }

    /// <summary>
    ///     Test that no malformed text makes linting or fixing throw.
    /// </summary>
    [Fact]
    public void YamlLint_LintAndFix_EdgeInputs_NeverThrow()
    {
        // Arrange: the written edge cases, with every rule enabled
        var texts = EdgeInputs.Written;

        // Act and Assert: lint and fix each one; nothing throws, and the problems that remain are reported
        Assert.NotEmpty(texts);
        foreach (var text in texts)
        {
            var linted = YamlLinter.LintText(text, "a.yaml", EdgeInputs.AllRules);
            var fixedFile = YamlFixer.FixText(text, "a.yaml", EdgeInputs.AllRules);
            Assert.NotNull(linted.Problems);
            Assert.NotNull(fixedFile.RemainingProblems);
        }
    }
    /// <summary>
    ///     Test that a file that does not parse is not modified and reports its syntax problem.
    /// </summary>
    [Fact]
    public async Task YamlLint_Fix_FileThatDoesNotParse_IsNotModifiedAndReported()
    {
        // Arrange: a file with an unclosed flow sequence and a trailing space
        using var temp = new TempDirectory();
        var content = "a: [1" + Yaml.Spaces(1) + "\nb: 2\n";
        var path = temp.WriteFile("a.yaml", content);

        // Act: fix the folder
        var result = await YamlFixer.FixFilesAsync(
            new FixFilesRequest { Settings = YamlLintSettings.Default, WorkingDirectory = temp.Path },
            TestContext.Current.CancellationToken);

        // Assert: the file is as it was and the syntax problem is reported
        var file = Assert.Single(result.Files);
        Assert.Multiple(
            () => Assert.Equal(content, File.ReadAllText(path)),
            () => Assert.False(file.WasWritten),
            () => Assert.Contains(file.RemainingProblems, problem => problem.RuleId == "syntax"));
    }

    /// <summary>
    ///     Test that a file that yamllint reports as a syntax error but that the YAML reader accepts (a tab after a
    ///     value, a bare document after a document end marker) is not modified and reports its syntax problem.
    /// </summary>
    [Theory]
    [InlineData("a: 1\t\nb: 2  \n")]
    [InlineData("a: 1  \n...\nb: 2\n")]
    public async Task YamlLint_Fix_FileThatYamllintRejects_IsNotModifiedAndReported(string content)
    {
        // Arrange: a file with a trailing space and a syntax error that only yamllint reports
        using var temp = new TempDirectory();
        var path = temp.WriteFile("a.yaml", content);

        // Act: fix the folder
        var result = await YamlFixer.FixFilesAsync(
            new FixFilesRequest { Settings = YamlLintSettings.Default, WorkingDirectory = temp.Path },
            TestContext.Current.CancellationToken);

        // Assert: the file is as it was and the syntax problem is reported
        var file = Assert.Single(result.Files);
        Assert.Multiple(
            () => Assert.Equal(content, File.ReadAllText(path)),
            () => Assert.False(file.WasWritten),
            () => Assert.Contains(file.RemainingProblems, problem => problem.RuleId == "syntax"));
    }

    /// <summary>
    ///     Test that a fixed file keeps its encoding, its byte order mark, and its line endings.
    /// </summary>
    [Fact]
    public async Task YamlLint_Fix_Files_KeepEncodingByteOrderMarkAndLineEndings()
    {
        // Arrange: a UTF-16 file with a byte order mark and carriage return and line feed endings, with a trailing space
        using var temp = new TempDirectory();
        var encoding = new System.Text.UnicodeEncoding(false, true);
        await File.WriteAllBytesAsync(
            temp.Combine("a.yaml"),
            [.. encoding.GetPreamble(), .. encoding.GetBytes(Yaml.LinesCrlf("---", "a: \u00E9" + Yaml.Spaces(2), "b: 2"))],
            TestContext.Current.CancellationToken);

        // Act: fix the folder with the settings that do not ask for another line ending
        var settings = YamlLintSettings.Default.WithRule("new-lines", RuleSettings.Disable());
        await YamlFixer.FixFilesAsync(
            new FixFilesRequest { Settings = settings, WorkingDirectory = temp.Path },
            TestContext.Current.CancellationToken);

        // Assert: the bytes are those of the fixed text in the same encoding, with the mark and the line endings
        var written = await File.ReadAllBytesAsync(temp.Combine("a.yaml"), TestContext.Current.CancellationToken);
        byte[] expected = [.. encoding.GetPreamble(), .. encoding.GetBytes(Yaml.LinesCrlf("---", "a: \u00E9", "b: 2"))];
        Assert.Equal(expected, written);
    }

    /// <summary>
    ///     Test that only the files that changed are written.
    /// </summary>
    [Fact]
    public async Task YamlLint_Fix_Files_AreWrittenOnlyWhenChanged()
    {
        // Arrange: a clean file with an old time stamp and a file with a problem
        using var temp = new TempDirectory();
        var clean = temp.WriteFile("clean.yaml", Yaml.Lines("---", "a: 1"));
        var stamp = new DateTime(2001, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(clean, stamp);
        var bad = temp.WriteFile("bad.yaml", Yaml.Lines("---", "a: 1" + Yaml.Spaces(1)));

        // Act: fix the folder
        var result = await YamlFixer.FixFilesAsync(
            new FixFilesRequest { Settings = YamlLintSettings.Default, WorkingDirectory = temp.Path },
            TestContext.Current.CancellationToken);

        // Assert: the clean file was not touched, the other was written, and the result counts them
        Assert.Multiple(
            () => Assert.Equal(stamp, File.GetLastWriteTimeUtc(clean)),
            () => Assert.Equal(Yaml.Lines("---", "a: 1"), File.ReadAllText(bad)),
            () => Assert.Equal((2, 1), (result.FilesChecked, result.FilesChanged)),
            () => Assert.Equal([true, false], result.Files.OrderBy(file => file.DisplayPath, StringComparer.Ordinal).Select(file => file.WasWritten)));
    }

    /// <summary>
    ///     Test that the rule settings, the directive comments, and the ignore patterns of a rule decide what is fixed.
    /// </summary>
    [Fact]
    public void YamlLint_Fix_RuleSettingsDirectivesAndIgnorePatterns_AreHonored()
    {
        // Arrange: a text with a trailing space and a wide gap, and a directive that disables the colons rule on its second line
        var text = Yaml.Lines("a:" + Yaml.Spaces(3) + "1" + Yaml.Spaces(1), "b:" + Yaml.Spaces(3) + "2" + Yaml.Spaces(1) + "# yamllint disable-line rule:colons");
        var onlyTrailing = new YamlLintSettings().WithRule("trailing-spaces", RuleSettings.Enable());
        var both = onlyTrailing.WithRule("colons", RuleSettings.Enable());
        var ignored = onlyTrailing.WithRule("colons", RuleSettings.Enable() with { Ignore = IgnorePatternSet.Parse("generated/") });

        // Act: fix with each set of settings and with an ignored and a not ignored path
        var withTrailing = YamlFixer.FixText(text, "a.yaml", onlyTrailing);
        var withBoth = YamlFixer.FixText(text, "a.yaml", both);
        var inIgnoredPath = YamlFixer.FixText(text, "generated/a.yaml", ignored);

        // Assert: a rule that is not enabled, a line that a directive names, and a path that the ignore patterns match are not fixed
        Assert.Multiple(
            () => Assert.Equal(
                Yaml.Lines("a:" + Yaml.Spaces(3) + "1", "b:" + Yaml.Spaces(3) + "2" + Yaml.Spaces(1) + "# yamllint disable-line rule:colons"),
                withTrailing.FixedText),
            () => Assert.Equal(
                Yaml.Lines("a: 1", "b:" + Yaml.Spaces(3) + "2" + Yaml.Spaces(1) + "# yamllint disable-line rule:colons"),
                withBoth.FixedText),
            () => Assert.Equal(withTrailing.FixedText, inIgnoredPath.FixedText));
    }

    /// <summary>
    ///     Test that a lint run says for each problem whether a fix run repairs it.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_Problems_ReportWhetherTheyAreFixable()
    {
        // Arrange: a trailing space, a forbidden flow mapping, and trailing spaces inside a block scalar
        var settings = new YamlLintSettings()
            .WithRule("trailing-spaces", RuleSettings.Enable())
            .WithRule("braces", RuleSettings.Enable(RuleLevel.Error, ("forbid", OptionValue.Boolean(true))));
        var text = Yaml.Lines("a: 1" + Yaml.Spaces(1), "b: {c: 1}", "d: |", "  e" + Yaml.Spaces(1));

        // Act: lint the text and a text that does not parse
        var problems = YamlLinter.LintText(text, "a.yaml", settings).Problems;
        var invalid = YamlLinter.LintText("a: [1\n", "a.yaml", settings).Problems;

        // Assert: only the first trailing space can be fixed (the one inside the block scalar is data), and no problem of a
        // text that does not parse can
        Assert.Multiple(
            () => Assert.Equal(
                [("trailing-spaces", 1, true), ("braces", 2, false), ("trailing-spaces", 4, false)],
                problems.Select(problem => (problem.RuleId, problem.Line, problem.Fixable))),
            () => Assert.NotEmpty(invalid),
            () => Assert.All(invalid, problem => Assert.False(problem.Fixable)));
    }

    /// <summary>
    ///     Test that the problems that a fix leaves are those that a lint of the fixed text reports.
    /// </summary>
    [Fact]
    public void YamlLint_Fix_RemainingProblems_AreThoseOfTheFixedText()
    {
        // Arrange: a text with a problem that is fixed and one that cannot be, with the second at warning level
        var settings = new YamlLintSettings()
            .WithRule("trailing-spaces", RuleSettings.Enable())
            .WithRule("braces", RuleSettings.Enable(RuleLevel.Warning, ("forbid", OptionValue.Boolean(true))));
        var text = Yaml.Lines("a: {b: 1}" + Yaml.Spaces(1));

        // Act: fix, and lint the fixed text
        var fixedFile = YamlFixer.FixText(text, "a.yaml", settings);
        var linted = YamlLinter.LintText(fixedFile.FixedText, "a.yaml", settings);

        // Assert: the same problems, with their level and flag, and the counts of the result
        var result = new FixResult([fixedFile], []);
        Assert.Multiple(
            () => Assert.Equal(linted.Problems, fixedFile.RemainingProblems),
            () => Assert.Equal(["braces"], fixedFile.RemainingProblems.Select(problem => problem.RuleId)),
            () => Assert.Equal((0, 1), (result.ErrorCount, result.WarningCount)));
    }

    /// <summary>
    ///     Test that a dry run leaves the files as they are and reports the fixed text and its diff.
    /// </summary>
    [Fact]
    public async Task YamlLint_Fix_DryRun_WritesNothingAndReportsTheFix()
    {
        // Arrange: a file with a problem
        using var temp = new TempDirectory();
        var content = Yaml.Lines("---", "a: 1" + Yaml.Spaces(2), "b: 2");
        var path = temp.WriteFile("a.yaml", content);

        // Act: fix without writing
        var result = await YamlFixer.FixFilesAsync(
            new FixFilesRequest { Settings = YamlLintSettings.Default, WorkingDirectory = temp.Path, WriteChanges = false },
            TestContext.Current.CancellationToken);

        // Assert: the file is as it was, and the result has the fixed text and the unified diff
        var file = Assert.Single(result.Files);
        Assert.Multiple(
            () => Assert.Equal(content, File.ReadAllText(path)),
            () => Assert.False(file.WasWritten),
            () => Assert.Equal(Yaml.Lines("---", "a: 1", "b: 2"), file.FixedText),
            () => Assert.Equal("--- a/a.yaml\n+++ b/a.yaml\n@@ -1,3 +1,3 @@\n ---\n-a: 1  \n+a: 1\n b: 2\n", file.ToUnifiedDiff()),
            () => Assert.Equal(1, result.FilesChanged));
    }

    /// <summary>
    ///     Test that a path that does not exist is a failure of the result while the other files are fixed.
    /// </summary>
    [Fact]
    public async Task YamlLint_FixFiles_MissingPath_IsFailureAndOthersAreFixed()
    {
        // Arrange: a path that does not exist and a file with a problem
        using var temp = new TempDirectory();
        var path = temp.WriteFile("a.yaml", Yaml.Lines("---", "a: 1" + Yaml.Spaces(1)));

        // Act: fix both paths
        var result = await YamlFixer.FixFilesAsync(
            new FixFilesRequest { Settings = YamlLintSettings.Default, WorkingDirectory = temp.Path, Paths = ["missing.yaml", "a.yaml"] },
            TestContext.Current.CancellationToken);

        // Assert: the missing path is a failure and the file was fixed
        Assert.Multiple(
            () => Assert.Equal(["missing.yaml"], result.Failures.Select(failure => failure.Path)),
            () => Assert.Equal(Yaml.Lines("---", "a: 1"), File.ReadAllText(path)));
    }

    /// <summary>
    ///     Test that a canceled token stops the fixing of files.
    /// </summary>
    [Fact]
    public async Task YamlLint_FixFiles_CanceledToken_ThrowsOperationCanceled()
    {
        // Arrange: a file and a token that is already canceled
        using var temp = new TempDirectory();
        temp.WriteFile("a.yaml", "a: 1\n");
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        // Act and assert: fixing is canceled
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => YamlFixer.FixFilesAsync(
            new FixFilesRequest { Settings = YamlLintSettings.Default, WorkingDirectory = temp.Path },
            source.Token));
    }

    /// <summary>
    ///     Test that the rules for anchors, repeated keys, key order, and quoted strings report their findings with the
    ///     yamllint message at the yamllint position, and that the options turn on the checks that are off by default.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_KeyAndStringRuleViolations_ReportsProblems()
    {
        // Arrange: an alias that no anchor declares, a repeated key, a key out of order, a plain string, and settings
        // that turn on the key order and the quoted strings
        var text = Yaml.Lines("---", "b: v", "a: *x", "b: 2");
        var all = YamlLintSettings.Default
            .WithRule("key-ordering", RuleSettings.Enable())
            .WithRule("quoted-strings", RuleSettings.Enable(RuleLevel.Warning));

        // Act: lint with the default settings and with the settings that turn the rules on
        var byDefault = YamlLinter.LintText(text, "k.yaml", YamlLintSettings.Default).Problems;
        var turnedOn = YamlLinter.LintText(text, "k.yaml", all).Problems;

        // Assert: the default settings check the aliases and the repeated keys, and the others check all four rules
        Assert.Multiple(
            () => Assert.Equal(
                [
                    new LintProblem("k.yaml", 3, 4, RuleLevel.Error, "anchors", "found undeclared alias \"x\""),
                    new LintProblem("k.yaml", 4, 1, RuleLevel.Error, "key-duplicates", "duplication of key \"b\" in mapping")
                ],
                byDefault),
            () => Assert.Equal(
                [
                    new LintProblem("k.yaml", 2, 4, RuleLevel.Warning, "quoted-strings", "string value is not quoted with any quotes", Fixable: true),
                    new LintProblem("k.yaml", 3, 1, RuleLevel.Error, "key-ordering", "wrong ordering of key \"a\" in mapping", UnsafeFixable: true),
                    new LintProblem("k.yaml", 3, 4, RuleLevel.Error, "anchors", "found undeclared alias \"x\""),
                    new LintProblem("k.yaml", 4, 1, RuleLevel.Error, "key-duplicates", "duplication of key \"b\" in mapping")
                ],
                turnedOn));
    }

    /// <summary>
    ///     Test that the presets follow their definitions for these rules: the aliases and the repeated keys are errors in
    ///     both presets, and the key order and the quoted strings are not checked in either.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_KeyAndStringRulePresets_FollowTheirDefinition()
    {
        // Arrange: a document that violates all four rules
        var text = Yaml.Lines("---", "b: v", "a: *x", "b: 2");

        // Act: lint with both presets
        var byDefault = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems;
        var relaxed = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Relaxed).Problems;

        // Assert: the same two errors in both presets
        Assert.Multiple(
            () => Assert.Equal([("anchors", RuleLevel.Error), ("key-duplicates", RuleLevel.Error)], byDefault.Select(p => (p.RuleId, p.Level))),
            () => Assert.Equal([("anchors", RuleLevel.Error), ("key-duplicates", RuleLevel.Error)], relaxed.Select(p => (p.RuleId, p.Level))));
    }

    /// <summary>
    ///     Test that the fix of a long line that would add a problem of another enabled rule is refused and reported, and
    ///     the line stays as it was.
    /// </summary>
    [Fact]
    public void YamlLint_Fix_LongLineFixThatWouldAddAProblem_IsRefusedAndReported()
    {
        // Arrange: a flow sequence whose break after a comma would be indented less than the indentation rule expects
        var text = Yaml.Lines(
            "---",
            "item:",
            "  children: [ReviewMark-PathHelpers-SafeCombine, ReviewMark-PathHelpers-NullRejection, "
                + "ReviewMark-PathHelpers-TraversalRejection]");
        var settings = YamlLintSettings.Default
            .WithRule("line-length", RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Integer(120))));

        // Act: fix
        var fixedFile = YamlFixer.FixText(text, "a.yaml", settings);

        // Assert: the text is unchanged and the long line is reported with the reason
        var refused = Assert.Single(fixedFile.RefusedFixes);
        Assert.Multiple(
            () => Assert.Equal(text, fixedFile.FixedText),
            () => Assert.Equal("line-length", refused.RuleId),
            () => Assert.Contains("indentation", refused.Reason, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Test that the long lines of a file are shortened only where every value keeps how it is written, that no
    ///     comment moves off its line, and that each long line that is left is reported with a reason.
    /// </summary>
    [Fact]
    public void YamlLint_Fix_LongLines_KeepHowValuesAreWrittenAndAreReportedWithAReason()
    {
        // Arrange: a plain value, a literal block, and a SHA-pinned action with its version comment, all too long for 60
        var text = Yaml.Lines(
            "---",
            "summary: a plain value that is long enough to be broken at one of its spaces",
            "script: |",
            "  curl --fail --silent --show-error --location https://example.com/a",
            "steps:",
            "  - uses: actions/checkout@0123456789abcdef0123456789abcdef01234567  # v4.1.1");
        var settings = YamlLintSettings.Default
            .WithRule("line-length", RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Integer(60))));

        // Act: fix
        var fixedFile = YamlFixer.FixText(text, "a.yaml", settings);

        // Assert: only the plain value is broken; the script and the action stay as they were and are reported
        Assert.Multiple(
            () => Assert.Equal(
                Yaml.Lines(
                    "---",
                    "summary: a plain value that is long enough to be broken at",
                    "  one of its spaces",
                    "script: |",
                    "  curl --fail --silent --show-error --location https://example.com/a",
                    "steps:",
                    "  - uses: actions/checkout@0123456789abcdef0123456789abcdef01234567  # v4.1.1"),
                fixedFile.FixedText),
            () => Assert.Equal([5, 7], fixedFile.RefusedFixes.Select(refused => refused.Line)),
            () => Assert.All(fixedFile.RefusedFixes, refused => Assert.False(string.IsNullOrWhiteSpace(refused.Reason))),
            () => Assert.Equal([5, 7], fixedFile.RemainingProblems.Select(problem => problem.Line)));
    }
}
