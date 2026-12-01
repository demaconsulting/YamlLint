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
        var settings = YamlLintSettings.Default with { Ignore = IgnorePatternSet.Parse("generated/") };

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
        // Arrange: a text that violates all five implemented rules
        var text = "a: 1 \r\n\r\n\r\n\r\nb: " + new string('x', 40) + " " + new string('y', 40);

        // Act: lint with the default settings
        var problems = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems;

        // Assert: each implemented rule reports
        Assert.Equal(
            RuleCatalog.ImplementedRuleIds,
            problems.Select(p => p.RuleId).Distinct().Order(StringComparer.Ordinal));
    }

    /// <summary>
    ///     Test that invalid YAML is reported as a syntax problem with a position.
    /// </summary>
    [Fact]
    public void YamlLint_Lint_InvalidYaml_ReportsSyntaxProblem()
    {
        // Arrange: a mapping with a wrongly indented key
        var text = Yaml.Lines("a:", "  b: 1", " c: 2");

        // Act: lint with the default settings
        var problems = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems;

        // Assert: the syntax problem is an error at the position of the bad indentation
        var problem = Assert.Single(problems);
        Assert.Multiple(
            () => Assert.Equal("syntax", problem.RuleId),
            () => Assert.Equal(RuleLevel.Error, problem.Level),
            () => Assert.Equal((3, 2), (problem.Line, problem.Column)));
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

        // Act: lint with the default settings
        var problems = YamlLinter.LintText(text, "a.yaml", YamlLintSettings.Default).Problems;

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
        var first = YamlLinter.LintText(text, "dir/a.yaml", YamlLintSettings.Default).Problems;
        var second = YamlLinter.LintText(text, "dir/a.yaml", YamlLintSettings.Default).Problems;

        // Assert: every field is set and the order is the same in both runs
        Assert.Multiple(
            () => Assert.Equal(
                [
                    new LintProblem("dir/a.yaml", 2, 5, RuleLevel.Error, "trailing-spaces", "trailing spaces"),
                    new LintProblem("dir/a.yaml", 2, 7, RuleLevel.Error, "new-line-at-end-of-file", "no new line character at the end of file")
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
                Settings = YamlLintSettings.Default,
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
}
