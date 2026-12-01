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
using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Configuration;

/// <summary>
///     Unit tests for <see cref="SettingsLoader"/> that involve files: <c>extends</c> with presets and with
///     files, cycle detection, and <see cref="SettingsLoader.LoadFileAsync"/>.
/// </summary>
/// <remarks>
///     Every test builds its own temporary folder and passes paths explicitly, so none of them depends on the
///     current directory.
/// </remarks>
public class SettingsLoaderFileTests
{
    /// <summary>
    ///     Joins lines into a text with line feeds, ending with one.
    /// </summary>
    /// <param name="lines">The lines.</param>
    /// <returns>The text.</returns>
    private static string Lines(params string[] lines) => string.Join("\n", lines) + "\n";

    /// <summary>
    ///     Loads a configuration file that must be valid.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>The settings.</returns>
    private static async Task<YamlLintSettings> LoadAsync(string path)
    {
        var result = await SettingsLoader.LoadFileAsync(path, TestContext.Current.CancellationToken);
        Assert.True(result.Succeeded, string.Join(Environment.NewLine, result.Diagnostics));
        return result.Settings!;
    }

    /// <summary>
    ///     Validates that extending the default preset gives the preset's rules, with the file's changes.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_ExtendsDefault_GivesPresetWithChanges()
    {
        // Arrange and act: extend the default and disable one rule
        var result = SettingsLoader.Parse(Lines("extends: default", "rules:", "  comments-indentation: disable"));

        // Assert: the preset, except for the changed rule
        Assert.True(result.Succeeded);
        var settings = result.Settings!;
        Assert.False(settings.GetRule("comments-indentation").Enabled);
        Assert.Equal(YamlLintSettings.Default.GetRule("braces"), settings.GetRule("braces"));
        Assert.Equal(RuleLevel.Warning, settings.GetRule("truthy").Level);
        Assert.Equal(YamlLintSettings.Default.YamlFiles, settings.YamlFiles);
    }

    /// <summary>
    ///     Validates that extending the relaxed preset merges options with the preset's options.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_ExtendsRelaxed_MergesOptionsWithPresetOptions()
    {
        // Arrange and act: set one option of a rule that relaxed adjusts, and re-enable a rule it disables
        var result = SettingsLoader.Parse(Lines(
            "extends: relaxed",
            "rules:",
            "  line-length:",
            "    max: 120",
            "  truthy: enable"));

        // Assert: relaxed's level and option stay, the new option is added, truthy starts fresh
        var settings = result.Settings!;
        var lineLength = settings.GetRule("line-length");
        Assert.Equal(RuleLevel.Warning, lineLength.Level);
        Assert.Equal(OptionValue.Integer(120), lineLength.Options["max"]);
        Assert.Equal(OptionValue.Boolean(true), lineLength.Options["allow-non-breakable-inline-mappings"]);
        Assert.True(settings.GetRule("truthy").Enabled);
        Assert.Equal(RuleLevel.Error, settings.GetRule("truthy").Level);
    }

    /// <summary>
    ///     Validates that a preset name wins over a file of the same name in the base directory.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_ExtendsPresetName_WinsOverFileOfSameName()
    {
        // Arrange: a file called "default" that would disable everything
        using var directory = new TempDirectory();
        directory.WriteFile("default", "rules: {}\n");

        // Act: extend "default"
        var result = SettingsLoader.Parse("extends: default\n", "c.yaml", directory.Path);

        // Assert: the preset is used
        Assert.Same(YamlLintSettings.Default.Rules["braces"], result.Settings!.Rules["braces"]);
    }

    /// <summary>
    ///     Validates that an extended file is resolved against the directory of the file that extends it, and
    ///     that its values are overlaid by the extending file.
    /// </summary>
    [Fact]
    public async Task SettingsLoader_LoadFileAsync_ExtendsRelativeFile_OverlaysChildOnBase()
    {
        // Arrange: a base in a sibling folder and a child that extends it by a relative path
        using var directory = new TempDirectory();
        directory.WriteFile("shared/base.yaml", Lines(
            "extends: default",
            "yaml-files:",
            "  - '*.base'",
            "ignore: |",
            "  /base-ignored/",
            "rules:",
            "  line-length:",
            "    max: 100",
            "    level: warning"));
        var child = directory.WriteFile("project/.yamllint.yaml", Lines(
            "extends: ../shared/base.yaml",
            "rules:",
            "  line-length:",
            "    allow-non-breakable-words: false"));

        // Act: load the child
        var settings = await LoadAsync(child);

        // Assert: the base's options and level stay, the child adds an option, absent top-level values are inherited
        var rule = settings.GetRule("line-length");
        Assert.Equal(RuleLevel.Warning, rule.Level);
        Assert.Equal(OptionValue.Integer(100), rule.Options["max"]);
        Assert.Equal(OptionValue.Boolean(false), rule.Options["allow-non-breakable-words"]);
        Assert.Equal(["*.base"], settings.YamlFiles);
        Assert.True(settings.Ignore!.IsIgnored("base-ignored/a.yaml"));
        Assert.Equal(RuleLevel.Error, settings.GetRule("braces").Level);
    }

    /// <summary>
    ///     Validates that the ignore patterns and file patterns of the extending file replace those of the base.
    /// </summary>
    [Fact]
    public async Task SettingsLoader_LoadFileAsync_ChildIgnoreAndYamlFiles_ReplaceBase()
    {
        // Arrange: a base with values and a child that states its own
        using var directory = new TempDirectory();
        directory.WriteFile("base.yaml", Lines("yaml-files: ['*.base']", "ignore: /base/"));
        var child = directory.WriteFile("child.yaml", Lines("extends: base.yaml", "yaml-files: ['*.child']", "ignore: /child/"));

        // Act: load the child
        var settings = await LoadAsync(child);

        // Assert: only the child's values remain
        Assert.Equal(["*.child"], settings.YamlFiles);
        Assert.Equal(["/child/"], settings.Ignore!.Patterns);
    }

    /// <summary>
    ///     Validates that extends chains through several files and that each path is relative to its own file.
    /// </summary>
    [Fact]
    public async Task SettingsLoader_LoadFileAsync_ExtendsChain_ResolvesEachRelativeToItsFile()
    {
        // Arrange: c extends sub/b, which extends ../a
        using var directory = new TempDirectory();
        directory.WriteFile("a.yaml", Lines("rules:", "  braces: enable", "  colons: enable"));
        directory.WriteFile("sub/b.yaml", Lines("extends: ../a.yaml", "rules:", "  colons: disable", "  commas: enable"));
        var c = directory.WriteFile("c.yaml", Lines("extends: sub/b.yaml", "rules:", "  hyphens: enable"));

        // Act: load the last file
        var settings = await LoadAsync(c);

        // Assert: the effects of all three files, in order
        Assert.Equal(
            ["braces", "commas", "hyphens"],
            settings.Rules.Where(r => r.Value.Enabled).Select(r => r.Key));
    }

    /// <summary>
    ///     Validates that two files that extend each other are reported as a cycle instead of looping.
    /// </summary>
    [Fact]
    public async Task SettingsLoader_LoadFileAsync_ExtendsCycle_ReportsErrorAtExtendsValue()
    {
        // Arrange: a extends b and b extends a
        using var directory = new TempDirectory();
        var a = directory.WriteFile("a.yaml", "extends: b.yaml\n");
        directory.WriteFile("b.yaml", "extends: a.yaml\n");

        // Act: load a
        var result = await SettingsLoader.LoadFileAsync(a, TestContext.Current.CancellationToken);

        // Assert: one error, in b (where the cycle closes), at its extends value
        Assert.False(result.Succeeded);
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(directory.Combine("b.yaml"), diagnostic.FilePath);
        Assert.Equal((1, 10), (diagnostic.Line, diagnostic.Column));
        Assert.Contains("extend each other", diagnostic.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a file that extends itself is a cycle.
    /// </summary>
    [Fact]
    public async Task SettingsLoader_LoadFileAsync_ExtendsItself_IsCycle()
    {
        // Arrange: a file that extends itself
        using var directory = new TempDirectory();
        var self = directory.WriteFile("self.yaml", "extends: self.yaml\n");

        // Act: load it
        var result = await SettingsLoader.LoadFileAsync(self, TestContext.Current.CancellationToken);

        // Assert: reported once, at the extends value of the file
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(self, diagnostic.FilePath);
        Assert.Contains("extend each other", diagnostic.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a missing extended file is reported at the extends value.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_ExtendsMissingFile_ReportsErrorAtValue()
    {
        // Arrange and act: extend a file that does not exist
        using var directory = new TempDirectory();
        var result = SettingsLoader.Parse(Lines("rules: {}", "extends: nowhere.yaml"), "c.yaml", directory.Path);

        // Assert: one error at the value
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal((2, 10), (diagnostic.Line, diagnostic.Column));
        Assert.Contains("cannot read the extended configuration \"nowhere.yaml\"", diagnostic.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that an extends value that is not a name or path is an error.
    /// </summary>
    [Fact]
    public void SettingsLoader_Parse_ExtendsInvalidValue_IsError()
    {
        // Arrange and act: a list and an empty value
        var list = Assert.Single(SettingsLoader.Parse("extends: [default]\n", "c.yaml").Diagnostics);
        var empty = Assert.Single(SettingsLoader.Parse("extends:\n", "c.yaml").Diagnostics);

        // Assert: both reported at the value
        Assert.Equal((1, 10), (list.Line, list.Column));
        Assert.Equal(1, empty.Line);
        Assert.Contains("\"extends\" must be", list.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the errors of an extended file are reported with that file's name and position,
    ///     after the errors of the extending file.
    /// </summary>
    [Fact]
    public async Task SettingsLoader_LoadFileAsync_ErrorInExtendedFile_IsReportedWithItsFile()
    {
        // Arrange: a base with an unknown rule and a child with an unknown key
        using var directory = new TempDirectory();
        var baseFile = directory.WriteFile("base.yaml", Lines("rules:", "  nonexistent: enable"));
        var child = directory.WriteFile("child.yaml", Lines("extends: base.yaml", "bogus: 1"));

        // Act: load the child
        var result = await SettingsLoader.LoadFileAsync(child, TestContext.Current.CancellationToken);

        // Assert: the child's error first, then the base's, each with its own file and position
        Assert.False(result.Succeeded);
        Assert.Equal([child, baseFile], result.Diagnostics.Select(d => d.FilePath));
        Assert.Equal([(2, 1), (2, 3)], result.Diagnostics.Select(d => (d.Line!.Value, d.Column!.Value)));
    }

    /// <summary>
    ///     Validates that a configuration file loads and that its path is used for diagnostics.
    /// </summary>
    [Fact]
    public async Task SettingsLoader_LoadFileAsync_ValidFile_LoadsSettings()
    {
        // Arrange: a configuration file in the style of this repository's own
        using var directory = new TempDirectory();
        var path = directory.WriteFile(".yamllint.yaml", Lines("extends: default", "rules:", "  line-length:", "    max: 120"));

        // Act: load it
        var settings = await LoadAsync(path);

        // Assert: the settings are loaded
        Assert.Equal(OptionValue.Integer(120), settings.GetRule("line-length").Options["max"]);

        // Act: load a broken file to see the path in the diagnostic
        var broken = directory.WriteFile("broken.yaml", "bogus: 1\n");
        var result = await SettingsLoader.LoadFileAsync(broken, TestContext.Current.CancellationToken);

        // Assert: the diagnostic names the file as given
        Assert.Equal(broken, Assert.Single(result.Diagnostics).FilePath);
    }

    /// <summary>
    ///     Validates that a missing file is a diagnostic with the file name and no position, not an exception.
    /// </summary>
    [Fact]
    public async Task SettingsLoader_LoadFileAsync_MissingFile_ReturnsDiagnosticWithoutPosition()
    {
        // Arrange: a path that does not exist
        using var directory = new TempDirectory();
        var path = directory.Combine("missing.yaml");

        // Act: load it
        var result = await SettingsLoader.LoadFileAsync(path, TestContext.Current.CancellationToken);

        // Assert: one diagnostic with the file and no position
        Assert.False(result.Succeeded);
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(path, diagnostic.FilePath);
        Assert.Null(diagnostic.Line);
        Assert.Contains("cannot read configuration file", diagnostic.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that files with a UTF-8 or UTF-16 byte order mark load.
    /// </summary>
    /// <param name="encodingName">The encoding to write the file with.</param>
    [Theory]
    [InlineData("utf-8-bom")]
    [InlineData("utf-16")]
    public async Task SettingsLoader_LoadFileAsync_ByteOrderMarkFiles_Load(string encodingName)
    {
        // Arrange: a file written with a byte order mark
        using var directory = new TempDirectory();
        var path = directory.Combine("c.yaml");
        Encoding encoding = encodingName == "utf-16" ? new UnicodeEncoding(false, true) : new UTF8Encoding(true);
        await File.WriteAllTextAsync(path, Lines("rules:", "  braces: enable"), encoding, TestContext.Current.CancellationToken);

        // Act: load it
        var settings = await LoadAsync(path);

        // Assert: the content was decoded
        Assert.True(settings.GetRule("braces").Enabled);
    }

    /// <summary>
    ///     Validates that a canceled token stops the load with an <see cref="OperationCanceledException"/>.
    /// </summary>
    [Fact]
    public async Task SettingsLoader_LoadFileAsync_CanceledToken_ThrowsOperationCanceledException()
    {
        // Arrange: an existing file and a token that is already canceled
        using var directory = new TempDirectory();
        var path = directory.WriteFile("c.yaml", "rules: {}\n");
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        // Act and assert: the load is canceled
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => SettingsLoader.LoadFileAsync(path, source.Token));
    }

    /// <summary>
    ///     Validates that a null or empty path is a programming error.
    /// </summary>
    [Fact]
    public async Task SettingsLoader_LoadFileAsync_NullOrEmptyPath_Throws()
    {
        // Arrange, act, and assert: null and empty
        await Assert.ThrowsAsync<ArgumentNullException>(() => SettingsLoader.LoadFileAsync(null!, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentException>(() => SettingsLoader.LoadFileAsync(string.Empty, TestContext.Current.CancellationToken));
    }
}
