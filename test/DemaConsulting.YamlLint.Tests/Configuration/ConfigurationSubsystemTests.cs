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
    ///     Reads the <c>max</c> option of the <c>line-length</c> rule, which the resolution tests use to tell
    ///     which configuration was applied.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <returns>The value of the option.</returns>
    private static int LineLengthMax(YamlLintSettings settings)
    {
        Assert.True(settings.GetRule("line-length").Options["max"].TryGetInteger(out var max));
        return max;
    }

    /// <summary>
    ///     Validates that a configuration file named <c>.yamllint.yml</c> is discovered from a nested folder.
    /// </summary>
    [Fact]
    public async Task ConfigurationSubsystem_DiscoveredYmlConfiguration_LoadsSettings()
    {
        // Arrange: only the .yml spelling exists, above the start folder
        using var directory = new TempDirectory();
        var expected = directory.WriteFile(".yamllint.yml", "rules:\n  line-length:\n    max: 333\n");
        var start = directory.CreateDirectory("a/b");

        // Act: discover and load
        var path = SettingsLocator.Find(start);
        var settings = (await SettingsLoader.LoadFileAsync(path!, TestContext.Current.CancellationToken)).Settings!;

        // Assert: the .yml file was found and its settings were loaded
        Assert.Equal(expected, path);
        Assert.Equal(333, LineLengthMax(settings));
    }

    /// <summary>
    ///     Validates that configuration text is loaded into settings without a file.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_ParseText_LoadsSettings()
    {
        // Arrange and act: parse configuration text with a source name
        var result = SettingsLoader.Parse("extends: default\nrules:\n  line-length:\n    max: 444\n", "text.yaml");

        // Assert: the settings carry the text's option on top of the preset
        Assert.True(result.Succeeded);
        Assert.Equal(444, LineLengthMax(result.Settings!));
        Assert.Equal(RuleLevel.Error, result.Settings!.GetRule("line-length").Level);
    }

    /// <summary>
    ///     Validates that inline configuration data is loaded into settings, as a preset name and as YAML.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_ParseConfigData_PresetNameAndYaml_LoadSettings()
    {
        // Arrange and act: a preset name, and inline YAML
        var preset = SettingsLoader.ParseConfigData("relaxed");
        var inline = SettingsLoader.ParseConfigData("{extends: default, rules: {line-length: {max: 555}}}");

        // Assert: the preset is the relaxed one; the YAML overrides the default
        Assert.True(preset.Succeeded);
        Assert.Equal(RuleLevel.Warning, preset.Settings!.GetRule("line-length").Level);
        Assert.True(inline.Succeeded);
        Assert.Equal(555, LineLengthMax(inline.Settings!));
    }

    /// <summary>
    ///     Validates that an unknown rule name and an invalid option of an implemented rule are both reported,
    ///     so that a mistyped configuration never loads partially.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_UnknownRuleAndInvalidOption_AreReportedWithoutSettings()
    {
        // Arrange and act: parse a configuration with an unknown rule and an invalid option
        var result = SettingsLoader.Parse(
            "rules:\n  no-such-rule: enable\n  line-length:\n    max: wide\n",
            "bad.yaml");

        // Assert: no settings, and one diagnostic per problem at its line
        Assert.False(result.Succeeded);
        Assert.Null(result.Settings);
        Assert.Equal([2, 4], result.Diagnostics.Select(d => d.Line));
    }

    /// <summary>
    ///     Validates that resolution prefers an explicit file over inline data and over a discoverable file.
    /// </summary>
    [Fact]
    public async Task ConfigurationSubsystem_Resolution_ExplicitFile_WinsOverDataAndDiscovery()
    {
        // Arrange: a discoverable file, an explicit file, and inline data, each with its own limit
        using var directory = new TempDirectory();
        directory.WriteFile(".yamllint.yaml", "rules:\n  line-length:\n    max: 333\n");
        var explicitFile = directory.WriteFile("conf/explicit.yaml", "rules:\n  line-length:\n    max: 111\n");

        // Act: resolve with all three
        var result = await SettingsResolver.ResolveAsync(
            directory.Path,
            explicitFile,
            "{rules: {line-length: {max: 222}}}",
            TestContext.Current.CancellationToken);

        // Assert: the explicit file applied
        Assert.True(result.Succeeded);
        Assert.Equal(111, LineLengthMax(result.Settings!));
        Assert.Equal(explicitFile, result.ConfigFile);
    }

    /// <summary>
    ///     Validates that resolution prefers inline data over a discoverable file.
    /// </summary>
    [Fact]
    public async Task ConfigurationSubsystem_Resolution_InlineData_WinsOverDiscovery()
    {
        // Arrange: a discoverable file and inline data
        using var directory = new TempDirectory();
        directory.WriteFile(".yamllint.yaml", "rules:\n  line-length:\n    max: 333\n");

        // Act: resolve with the data
        var result = await SettingsResolver.ResolveAsync(
            directory.Path,
            configData: "{rules: {line-length: {max: 222}}}",
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert: the data applied and no file was used
        Assert.True(result.Succeeded);
        Assert.Equal(222, LineLengthMax(result.Settings!));
        Assert.Null(result.ConfigFile);
    }

    /// <summary>
    ///     Validates that resolution uses the discovered file when nothing is given explicitly.
    /// </summary>
    [Fact]
    public async Task ConfigurationSubsystem_Resolution_DiscoveredFile_AppliesWhenNothingExplicit()
    {
        // Arrange: a discoverable file above the working directory
        using var directory = new TempDirectory();
        var discovered = directory.WriteFile(".yamllint.yaml", "rules:\n  line-length:\n    max: 333\n");
        var working = directory.CreateDirectory("sub");

        // Act: resolve with nothing explicit
        var result = await SettingsResolver.ResolveAsync(working, cancellationToken: TestContext.Current.CancellationToken);

        // Assert: the discovered file applied and its folder is the root
        Assert.True(result.Succeeded);
        Assert.Equal(333, LineLengthMax(result.Settings!));
        Assert.Equal(discovered, result.ConfigFile);
        Assert.Equal(directory.Path, result.SettingsRoot);
    }

    /// <summary>
    ///     Validates that resolution falls back to the default settings when no configuration exists.
    /// </summary>
    [Fact]
    public async Task ConfigurationSubsystem_Resolution_NothingFound_UsesDefaultSettings()
    {
        // Arrange: an empty folder on a machine where no parent holds a configuration
        using var directory = new TempDirectory();
        var parent = Path.GetDirectoryName(directory.Path);
        while (parent is not null)
        {
            Assert.SkipWhen(
                SettingsLocator.FileNames.Any(name => File.Exists(Path.Combine(parent, name))),
                "A parent of the temporary folder holds a yamllint configuration.");
            parent = Path.GetDirectoryName(parent);
        }

        // Act: resolve with nothing explicit
        var result = await SettingsResolver.ResolveAsync(directory.Path, cancellationToken: TestContext.Current.CancellationToken);

        // Assert: the default settings, no file, and the working directory as the root
        Assert.True(result.Succeeded);
        Assert.Same(YamlLintSettings.Default, result.Settings);
        Assert.Null(result.ConfigFile);
        Assert.Equal(directory.Path, result.SettingsRoot);
    }

    /// <summary>
    ///     Validates that a configuration that cannot be loaded is returned as diagnostics, not as settings,
    ///     and does not fall back to another source.
    /// </summary>
    [Fact]
    public async Task ConfigurationSubsystem_Resolution_UnreadableExplicitFile_ReturnsDiagnosticsOnly()
    {
        // Arrange: a discoverable file, and an explicit file that does not exist
        using var directory = new TempDirectory();
        directory.WriteFile(".yamllint.yaml", "rules:\n  line-length:\n    max: 333\n");
        var missing = directory.Combine("missing.yaml");

        // Act: resolve with the missing file
        var result = await SettingsResolver.ResolveAsync(directory.Path, missing, cancellationToken: TestContext.Current.CancellationToken);

        // Assert: no settings, a diagnostic, and no fallback to the discoverable file
        Assert.False(result.Succeeded);
        Assert.Null(result.Settings);
        Assert.NotEmpty(result.Diagnostics);
    }

    /// <summary>
    ///     Validates that the locale of a configuration text is loaded into the settings.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_ParseText_LoadsLocale()
    {
        // Arrange and act: parse configuration text with a locale
        var result = SettingsLoader.Parse("locale: en_US.UTF-8\n", "locale.yaml");

        // Assert: the locale is kept in the settings
        Assert.True(result.Succeeded);
        Assert.Equal("en_US.UTF-8", result.Settings!.Locale);
    }

    /// <summary>
    ///     Validates that an extended file that is missing is reported as an error, not dropped.
    /// </summary>
    [Fact]
    public async Task ConfigurationSubsystem_ExtendsMissingFile_IsReported()
    {
        // Arrange: a configuration that extends a file that does not exist
        using var directory = new TempDirectory();
        var child = directory.WriteFile("child.yaml", "extends: missing-base.yaml\n");

        // Act: load it
        var result = await SettingsLoader.LoadFileAsync(child, TestContext.Current.CancellationToken);

        // Assert: no settings, and the error is at the extends value of the child
        Assert.False(result.Succeeded);
        Assert.Null(result.Settings);
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal((1, 10), (diagnostic.Line, diagnostic.Column));
    }

    /// <summary>
    ///     Validates that an <c>extends</c> value that is neither a name nor a path is reported as an error.
    /// </summary>
    /// <param name="yaml">The configuration text.</param>
    [Theory]
    [InlineData("extends: [default]\n")]
    [InlineData("extends: {a: b}\n")]
    [InlineData("extends:\n")]
    [InlineData("extends: [default, relaxed]\n")]
    public void ConfigurationSubsystem_ExtendsInvalidValue_IsReported(string yaml)
    {
        // Arrange and act: load a configuration whose extends value is a list, a mapping, or empty
        var result = SettingsLoader.Parse(yaml, "invalid.yaml");

        // Assert: no settings, and one error on the first line that names extends
        Assert.False(result.Succeeded);
        Assert.Null(result.Settings);
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(1, diagnostic.Line);
        Assert.Contains("\"extends\" must be", diagnostic.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that files that extend each other, or one that extends itself, are reported as an
    ///     error instead of looping.
    /// </summary>
    [Fact]
    public async Task ConfigurationSubsystem_ExtendsCycle_IsReported()
    {
        // Arrange: a extends b, b extends c, and c extends a; and a file that extends itself
        using var directory = new TempDirectory();
        var a = directory.WriteFile("a.yaml", "extends: b.yaml\n");
        directory.WriteFile("b.yaml", "extends: c.yaml\n");
        directory.WriteFile("c.yaml", "extends: a.yaml\n");
        var self = directory.WriteFile("self.yaml", "extends: self.yaml\n");

        // Act: load both
        var cycle = await SettingsLoader.LoadFileAsync(a, TestContext.Current.CancellationToken);
        var itself = await SettingsLoader.LoadFileAsync(self, TestContext.Current.CancellationToken);

        // Assert: each fails with one error that names the cycle
        Assert.False(cycle.Succeeded);
        Assert.Null(cycle.Settings);
        Assert.Contains("extend each other", Assert.Single(cycle.Diagnostics).Message, StringComparison.Ordinal);
        Assert.False(itself.Succeeded);
        Assert.Contains("extend each other", Assert.Single(itself.Diagnostics).Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that every one of the 23 rule names of yamllint is accepted in a configuration.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_AllRuleNames_AreAccepted()
    {
        // Arrange: a configuration that enables every rule that yamllint defines
        var yaml = "rules:\n" + string.Concat(RuleCatalog.RuleIds.Select(id => $"  {id}: enable\n"));

        // Act: load it
        var result = SettingsLoader.Parse(yaml, "all.yaml");

        // Assert: it loads, and every rule is enabled
        Assert.True(result.Succeeded, string.Join(Environment.NewLine, result.Diagnostics));
        Assert.All(RuleCatalog.RuleIds, id => Assert.True(result.Settings!.GetRule(id).Enabled, id));
    }

    /// <summary>
    ///     Validates that values of the wrong shape or type are all reported together, each at its position.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_InvalidValues_AreReportedTogether()
    {
        // Arrange and act: a bad rule value, a bad level, an unknown key, both ignore forms, a number for the
        // locale, and a typed file pattern
        var result = SettingsLoader.Parse(
            "unknown-key: 1\nlocale: 5\nyaml-files: [true]\nignore: a\nignore-from-file: b\nrules:\n  braces: maybe\n  colons:\n    level: fatal\n",
            "bad.yaml");

        // Assert: no settings, and one error per problem, in the order of their lines
        Assert.False(result.Succeeded);
        Assert.Null(result.Settings);
        Assert.Equal([1, 2, 3, 5, 7, 9], result.Diagnostics.Select(d => d.Line));
    }

    /// <summary>
    ///     Validates that malformed YAML in a configuration is reported with a position, and that no settings
    ///     are produced.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_MalformedYaml_IsReportedWithPosition()
    {
        // Arrange and act: a configuration with an unclosed flow sequence, and one with a duplicate key
        var malformed = SettingsLoader.Parse("rules: [braces\n", "m.yaml");
        var duplicate = SettingsLoader.Parse("rules: {}\nrules: {}\n", "d.yaml");

        // Assert: both are errors with a line, and neither gives settings
        Assert.False(malformed.Succeeded);
        Assert.Null(malformed.Settings);
        Assert.All(malformed.Diagnostics, d => Assert.NotNull(d.Line));
        Assert.False(duplicate.Succeeded);
        Assert.Equal(2, Assert.Single(duplicate.Diagnostics).Line);
    }

    /// <summary>
    ///     Validates that settings are immutable and complete: the collections they return cannot be changed by
    ///     casting, and every rule always has settings.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_InCodeSettings_AreImmutableAndComplete()
    {
        // Arrange: a new instance and the default preset
        var fresh = new YamlLintSettings();
        var preset = YamlLintSettings.Default;

        // Act: try to change the returned collections through their mutable interfaces
        var files = Assert.IsType<IList<string>>(preset.YamlFiles, exactMatch: false);
        var rules = Assert.IsType<IDictionary<string, RuleSettings>>(preset.Rules, exactMatch: false);

        // Assert: they are read-only, every rule has settings, and a new instance enables nothing
        Assert.True(files.IsReadOnly);
        Assert.True(rules.IsReadOnly);
        Assert.Equal(RuleCatalog.RuleIds, preset.Rules.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(RuleCatalog.RuleIds, fresh.Rules.Keys.Order(StringComparer.Ordinal));
        Assert.All(fresh.Rules.Values, rule => Assert.False(rule.Enabled));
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
