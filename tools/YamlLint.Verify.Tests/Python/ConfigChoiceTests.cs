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

using DemaConsulting.YamlLint.Verify.Cli;
using DemaConsulting.YamlLint.Verify.Python;

namespace DemaConsulting.YamlLint.Verify.Tests.Python;

/// <summary>
///     Unit tests for <see cref="ConfigChoice"/>.
/// </summary>
public class ConfigChoiceTests
{
    /// <summary>
    ///     Validates that the presets resolve to the library presets and the matching yamllint names.
    /// </summary>
    [Fact]
    public async Task ConfigChoice_ResolveAsync_Presets_UseTheLibraryPresetsAndYamllintNames()
    {
        // Arrange and act: resolve the two presets
        using var directory = new TemporaryDirectory();
        var configs = await ConfigChoice.ResolveAsync(["default", "RELAXED"], directory.FullPath);

        // Assert: names, yamllint arguments and the ignore patterns removed
        Assert.Equal(["default", "relaxed"], configs.Select(static c => c.Name));
        Assert.Equal(["-d", "default"], configs[0].PythonArguments);
        Assert.Equal(["-d", "relaxed"], configs[1].PythonArguments);
        Assert.All(configs, static c => Assert.Null(c.Settings.Ignore));
    }

    /// <summary>
    ///     Validates that no names select the default, relaxed and repository configurations.
    /// </summary>
    [Fact]
    public async Task ConfigChoice_ResolveAsync_NoNames_SelectsDefaultRelaxedAndRepo()
    {
        // Arrange: a directory with a repository configuration
        using var directory = new TemporaryDirectory();
        var file = directory.WriteFile(".yamllint.yaml", "extends: default\nrules:\n  line-length: disable\n");

        // Act: resolve no names
        var configs = await ConfigChoice.ResolveAsync([], directory.FullPath);

        // Assert: three configurations, the repository one from the file
        Assert.Equal(["default", "relaxed", "repo"], configs.Select(static c => c.Name));
        Assert.Equal("-d", configs[2].PythonArguments[0]);
        Assert.Contains("line-length", configs[2].PythonArguments[1], StringComparison.Ordinal);
        Assert.Equal(Path.GetDirectoryName(file), configs[2].PythonWorkingDirectory);
        Assert.Equal(YamlLint.Configuration.RuleLevel.Error, configs[0].Settings.GetRule("line-length").Level);
        Assert.False(configs[2].Settings.GetRule("line-length").Enabled);
    }

    /// <summary>
    ///     Validates that a configuration file is loaded by path and named after the file.
    /// </summary>
    [Fact]
    public async Task ConfigChoice_ResolveAsync_File_IsLoadedAndNamedAfterTheFile()
    {
        // Arrange: a configuration file below a folder
        using var directory = new TemporaryDirectory();
        var file = directory.WriteFile("conf/strict.yaml", "extends: relaxed\n");

        // Act: resolve it by a relative path
        var configs = await ConfigChoice.ResolveAsync(["conf/strict.yaml"], directory.FullPath);

        // Assert: named by file name, selected by path for yamllint
        var config = Assert.Single(configs);
        Assert.Equal("strict.yaml", config.Name);
        Assert.Equal("-d", config.PythonArguments[0]);
        Assert.Equal(Path.GetDirectoryName(file), config.PythonWorkingDirectory);
    }

    /// <summary>
    ///     Validates that the same configuration named twice is used once.
    /// </summary>
    [Fact]
    public async Task ConfigChoice_ResolveAsync_Duplicates_AreRemoved()
    {
        // Arrange and act: the same preset twice in different case
        using var directory = new TemporaryDirectory();
        var configs = await ConfigChoice.ResolveAsync(["default", "Default"], directory.FullPath);

        // Assert: once
        Assert.Single(configs);
    }

    /// <summary>
    ///     Validates that a missing configuration file is a usage error that names the file.
    /// </summary>
    [Fact]
    public async Task ConfigChoice_ResolveAsync_MissingFile_ThrowsUsageException()
    {
        // Arrange: a directory without the repository configuration
        using var directory = new TemporaryDirectory();

        // Act: resolve the repository configuration
        var exception = await Assert.ThrowsAsync<UsageException>(() => ConfigChoice.ResolveAsync(["repo"], directory.FullPath));

        // Assert: the message names the file
        Assert.Contains(".yamllint.yaml", exception.Message, StringComparison.Ordinal);
        Assert.Contains("does not exist", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the ignore settings are removed from the text that is passed to yamllint, and everything else is kept.
    /// </summary>
    [Fact]
    public void ConfigChoice_WithoutIgnoreText_RemovesIgnoreSettingsAndKeepsTheRest()
    {
        // Arrange: a configuration with both ignore settings and a rule
        using var directory = new TemporaryDirectory();
        var file = directory.WriteFile("c.yaml", "extends: default\nignore: |\n  **/.corpus/**\nignore-from-file: .gitignore\nrules:\n  line-length:\n    max: 120\n");

        // Act: read it without the ignore settings
        var text = ConfigChoice.WithoutIgnoreText(file);

        // Assert: the ignore settings are gone, the rest is kept
        Assert.DoesNotContain("ignore", text, StringComparison.Ordinal);
        Assert.Contains("extends", text, StringComparison.Ordinal);
        Assert.Contains("max: 120", text, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a configuration without a mapping is passed as an empty mapping.
    /// </summary>
    [Fact]
    public void ConfigChoice_WithoutIgnoreText_EmptyFile_IsAnEmptyMapping()
    {
        // Arrange: an empty file
        using var directory = new TemporaryDirectory();
        var file = directory.WriteFile("c.yaml", string.Empty);

        // Act and assert: an empty mapping
        Assert.Equal("{}", ConfigChoice.WithoutIgnoreText(file));
    }

    /// <summary>
    ///     Validates that a configuration that is not valid YAML is a usage error.
    /// </summary>
    [Fact]
    public void ConfigChoice_WithoutIgnoreText_InvalidYaml_ThrowsUsageException()
    {
        // Arrange: a file that is not valid YAML
        using var directory = new TemporaryDirectory();
        var file = directory.WriteFile("c.yaml", "rules: [1, 2\n");

        // Act and assert: a usage error
        Assert.Throws<UsageException>(() => ConfigChoice.WithoutIgnoreText(file));
    }

    /// <summary>
    ///     Validates that an invalid configuration file is a usage error that gives the reason.
    /// </summary>
    [Fact]
    public async Task ConfigChoice_ResolveAsync_InvalidFile_ThrowsUsageExceptionWithTheReason()
    {
        // Arrange: a configuration that enables a rule that does not exist
        using var directory = new TemporaryDirectory();
        directory.WriteFile("bad.yaml", "rules:\n  no-such-rule: enable\n");

        // Act: resolve it
        var exception = await Assert.ThrowsAsync<UsageException>(() => ConfigChoice.ResolveAsync(["bad.yaml"], directory.FullPath));

        // Assert: not valid, with a reason
        Assert.Contains("is not valid", exception.Message, StringComparison.Ordinal);
    }
}
