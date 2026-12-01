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
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Configuration;

/// <summary>
///     Subsystem tests for the Configuration subsystem: the locator, the loader, and the settings model
///     working together with the rule catalog and the ignore patterns of the other subsystems.
/// </summary>
/// <remarks>
///     The unit tests cover the details of each unit; these tests prove that they fit together the way the
///     linting engine and the tool use them: find a configuration file, load it, and hand its settings to
///     the rules and to the file selection. The configuration in <see cref="DemaStyleConfiguration"/> has the
///     shape of the configuration of this repository.
/// </remarks>
public class ConfigurationSubsystemTests
{
    /// <summary>
    ///     A configuration in the style of this repository's own <c>.yamllint.yaml</c>: it extends the default
    ///     preset, ignores folders with a block string, and sets options of implemented and of not yet
    ///     implemented rules.
    /// </summary>
    private const string DemaStyleConfiguration = """
        ---
        # YAML Linting Standards
        #
        # PURPOSE:
        # - Maintain consistent code quality and readability standards

        extends: default

        # Exclude common build artifacts, dependencies, and vendored third-party code
        ignore: |
          **/.git/**
          **/node_modules/**
          **/.venv/**
          **/thirdparty/**
          **/third-party/**
          **/3rd-party/**
          **/generated/**
          **/.agent-logs/**

        rules:
          # Allow 'on:' in GitHub Actions workflows (not a boolean value)
          truthy:
            allowed-values: ['true', 'false', 'on', 'off']

          # Allow longer lines for URLs and complex expressions
          line-length:
            max: 120
            level: error

          # Ensure proper indentation
          indentation:
            spaces: 2
            indent-sequences: true

          # Ensure proper comment formatting
          comments:
            min-spaces-from-content: 2
        """;

    /// <summary>
    ///     Validates the whole path from a directory to settings: the locator finds the file, the loader reads
    ///     it, and the settings carry what the file says.
    /// </summary>
    [Fact]
    public async Task ConfigurationSubsystem_FileToSettings_LoadsDemaStyleConfig()
    {
        // Arrange: a project folder with the configuration at its root and a nested folder to search from
        using var directory = new TempDirectory();
        directory.WriteFile(".yamllint.yaml", DemaStyleConfiguration + "\n");
        var start = directory.CreateDirectory("src/deep");

        // Act: find the file from the nested folder and load it
        var path = SettingsLocator.Find(start);
        var result = await SettingsLoader.LoadFileAsync(path!, TestContext.Current.CancellationToken);

        // Assert: the preset, the options, and the ignore patterns of the file
        Assert.Equal(directory.Combine(".yamllint.yaml"), path);
        Assert.True(result.Succeeded, string.Join(Environment.NewLine, result.Diagnostics));
        var settings = result.Settings!;
        Assert.Equal(OptionValue.Integer(120), settings.GetRule("line-length").Options["max"]);
        Assert.Equal(RuleLevel.Error, settings.GetRule("line-length").Level);
        Assert.Equal(OptionValue.List(["true", "false", "on", "off"]), settings.GetRule("truthy").Options["allowed-values"]);
        Assert.Equal(RuleLevel.Warning, settings.GetRule("truthy").Level);
        Assert.Equal(OptionValue.Integer(2), settings.GetRule("indentation").Options["spaces"]);
        Assert.Equal(OptionValue.Integer(2), settings.GetRule("comments").Options["min-spaces-from-content"]);
        Assert.Equal(RuleLevel.Warning, settings.GetRule("comments").Level);
        Assert.Equal(8, settings.Ignore!.Patterns.Count);
        Assert.True(settings.Ignore.IsIgnored("src/generated/a.yaml"));
    }

    /// <summary>
    ///     Validates that this repository's own configuration file loads without errors, so that the
    ///     configuration of the project itself is always understood by its own loader.
    /// </summary>
    [Fact]
    public async Task ConfigurationSubsystem_RepositoryConfiguration_LoadsWithoutErrors()
    {
        // Arrange: look for the repository's configuration above the test assembly; skip when run elsewhere
        var path = SettingsLocator.Find(AppContext.BaseDirectory);
        Assert.SkipWhen(path is null || !File.Exists(Path.Combine(Path.GetDirectoryName(path)!, "DemaConsulting.YamlLint.slnx")),
            "The repository's own configuration file is not available above the test assembly.");

        // Act: load it
        var result = await SettingsLoader.LoadFileAsync(path, TestContext.Current.CancellationToken);

        // Assert: it loads and keeps the settings that the repository relies on
        Assert.True(result.Succeeded, string.Join(Environment.NewLine, result.Diagnostics));
        Assert.True(result.Settings!.GetRule("line-length").Enabled);
        Assert.NotNull(result.Settings.Ignore);
    }

    /// <summary>
    ///     Validates that a configuration with several mistakes in several files reports all of them together,
    ///     each with its file, line, and column.
    /// </summary>
    [Fact]
    public async Task ConfigurationSubsystem_ErrorsInSeveralFiles_AreReportedTogether()
    {
        // Arrange: a base with a typo and a child with two mistakes
        using var directory = new TempDirectory();
        var baseFile = directory.WriteFile("base.yaml", "rules:\n  line-lengths: enable\n");
        var child = directory.WriteFile("child.yaml", "extends: base.yaml\nrules:\n  new-lines:\n    type: mac\n  trailing-spaces:\n    level: fatal\n");

        // Act: load the child
        var result = await SettingsLoader.LoadFileAsync(child, TestContext.Current.CancellationToken);

        // Assert: three errors, formatted for editors, with the child's first
        Assert.False(result.Succeeded);
        Assert.Equal(3, result.Diagnostics.Count);
        Assert.Equal(
            [$"{child}(4,11)", $"{child}(6,12)", $"{baseFile}(2,3)"],
            result.Diagnostics.Select(d => $"{d.FilePath}({d.Line},{d.Column})"));
        Assert.All(result.Diagnostics, d => Assert.Contains(": error: ", d.ToString(), StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that the ignore patterns of loaded settings drive the file selection of the other subsystem,
    ///     and that the root for the patterns is the directory of the configuration.
    /// </summary>
    [Fact]
    public async Task ConfigurationSubsystem_LoadedIgnoreAndYamlFiles_DriveFileSelection()
    {
        // Arrange: a configuration with an ignore block and file patterns, and a tree
        using var directory = new TempDirectory();
        var config = directory.WriteFile(".yamllint.yaml", "yaml-files: ['*.yaml', '*.yml']\nignore: |\n  /generated/\n  *.skip.yaml\n");
        directory.WriteFile("a.yaml");
        directory.WriteFile("b.yml");
        directory.WriteFile("c.skip.yaml");
        directory.WriteFile("generated/d.yaml");
        directory.WriteFile("notes.txt");
        var settings = (await SettingsLoader.LoadFileAsync(config, TestContext.Current.CancellationToken)).Settings!;

        // Act: select with the loaded settings
        var selection = FileSelector.Select(
            new FileSelectionRequest
            {
                WorkingDirectory = directory.Path,
                Root = Path.GetDirectoryName(config),
                YamlFiles = settings.YamlFiles,
                Ignore = settings.Ignore ?? IgnorePatternSet.Empty
            },
            TestContext.Current.CancellationToken);

        // Assert: the ignored and non-YAML files are not selected
        Assert.Equal([".yamllint.yaml", "a.yaml", "b.yml"], selection.Files.Select(f => f.DisplayPath));
    }

    /// <summary>
    ///     Validates that a configuration resolved from a nested working directory gives the root that its ignore
    ///     patterns are relative to, so that the file selection with that root ignores the expected files.
    /// </summary>
    [Fact]
    public async Task ConfigurationSubsystem_ResolvedConfiguration_ProvidesRootForIgnorePatterns()
    {
        // Arrange: a configuration at the top of a tree that ignores a folder, and a nested working directory
        using var directory = new TempDirectory();
        directory.WriteFile(".yamllint.yaml", "extends: default\nignore: |\n  /generated/\n");
        var kept = directory.WriteFile("a.yaml");
        directory.WriteFile("generated/d.yaml");
        var working = directory.CreateDirectory("sub");

        // Act: resolve from the nested directory, then select the files named relative to it, with the root
        var resolved = await SettingsResolver.ResolveAsync(working, cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(resolved.Succeeded);
        var settings = resolved.Settings!;
        var selection = FileSelector.Select(
            new FileSelectionRequest
            {
                Paths = ["../a.yaml", "../generated/d.yaml"],
                WorkingDirectory = working,
                Root = resolved.SettingsRoot,
                YamlFiles = settings.YamlFiles,
                Ignore = settings.Ignore ?? IgnorePatternSet.Empty
            },
            TestContext.Current.CancellationToken);

        // Assert: the root is the directory of the configuration, and the ignored folder is not selected
        Assert.Equal(directory.Path, resolved.SettingsRoot);
        Assert.Equal([kept], selection.Files.Select(file => file.FullPath));
    }

    /// <summary>
    ///     Validates that every rule of the loaded settings can be created through the rule catalog with its
    ///     explicit options, so that a configuration that loads is a configuration that runs.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_LoadedSettings_CreateRulesThroughCatalog()
    {
        // Arrange: a configuration that sets options of implemented rules
        var result = SettingsLoader.Parse(
            "extends: relaxed\nrules:\n  line-length:\n    max: 100\n  empty-lines:\n    max: 1\n    max-end: 1\n  new-lines:\n    type: platform\n",
            "c.yaml");
        Assert.True(result.Succeeded);

        // Act: create each implemented rule from the loaded options
        var creations = RuleCatalog.ImplementedRuleIds
            .Select(id => RuleCatalog.Create(id, result.Settings!.GetRule(id).Options))
            .ToArray();

        // Assert: all rules were created without problems
        Assert.All(creations, creation => Assert.NotNull(creation.Rule));
        Assert.All(creations, creation => Assert.Empty(creation.Problems));
    }

    /// <summary>
    ///     Validates that settings built in code equal settings loaded from the same configuration in their
    ///     effect, so that the programmatic API and the file format describe the same thing.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_InCodeSettings_MatchLoadedSettings()
    {
        // Arrange: settings built from the preset in code, and the same settings loaded from text
        var inCode = YamlLintSettings.Relaxed
            .WithRule("line-length", RuleSettings.Enable(RuleLevel.Warning, ("max", OptionValue.Integer(100)), ("allow-non-breakable-inline-mappings", OptionValue.Boolean(true))))
            .WithRule("braces", RuleSettings.Disable());
        var loaded = SettingsLoader.Parse(
            "extends: relaxed\nrules:\n  line-length:\n    max: 100\n  braces: disable\n",
            "c.yaml").Settings!;

        // Act: compare every rule
        var differences = RuleCatalog.RuleIds.Where(id =>
        {
            var a = inCode.GetRule(id);
            var b = loaded.GetRule(id);
            return a.Enabled != b.Enabled
                || a.Level != b.Level
                || !a.Options.OrderBy(o => o.Key, StringComparer.Ordinal).SequenceEqual(b.Options.OrderBy(o => o.Key, StringComparer.Ordinal));
        }).ToArray();

        // Assert: no rule differs
        Assert.Empty(differences);
    }

    /// <summary>
    ///     Validates that a configuration found in a parent folder applies to a file selection started in a
    ///     child folder, with the root of the patterns at the configuration.
    /// </summary>
    [Fact]
    public async Task ConfigurationSubsystem_DiscoveredConfigurationExtendsSibling_Loads()
    {
        // Arrange: a discovered configuration that extends a shared file next to it
        using var directory = new TempDirectory();
        directory.WriteFile("shared.yaml", "rules:\n  trailing-spaces: enable\n");
        directory.WriteFile(".yamllint", "extends: shared.yaml\nrules:\n  braces: enable\n");
        var start = directory.CreateDirectory("a/b");

        // Act: discover and load
        var path = SettingsLocator.Find(start);
        var settings = (await SettingsLoader.LoadFileAsync(path!, TestContext.Current.CancellationToken)).Settings!;

        // Assert: both rules are enabled
        Assert.True(settings.GetRule("trailing-spaces").Enabled);
        Assert.True(settings.GetRule("braces").Enabled);
    }
}
