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
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Configuration;

/// <summary>
///     Unit tests for <see cref="SettingsResolver"/>.
/// </summary>
/// <remarks>
///     The tests build configuration files in a temporary folder. The search for a configuration climbs to the
///     file system root, so a test that expects the defaults first checks that no parent of the temporary folder
///     holds a configuration and is skipped on a machine where one does.
/// </remarks>
[Collection("Sequential")]
public class SettingsResolverTests
{
    /// <summary>
    ///     Validates that an explicit file is loaded and that its directory is the settings root, even when a
    ///     configuration file is discoverable and inline data is given.
    /// </summary>
    [Fact]
    public async Task SettingsResolver_ResolveAsync_ExplicitFile_WinsAndRootIsItsDirectory()
    {
        // Arrange: a discoverable configuration, an explicit file in another folder, and inline data
        using var directory = new TempDirectory();
        directory.WriteFile(".yamllint.yaml", "extends: default\nrules:\n  line-length: disable\n");
        var explicitFile = directory.WriteFile("conf/custom.yaml", "extends: relaxed\n");

        // Act: resolve with the file and the data
        var result = await SettingsResolver.ResolveAsync(
            directory.Path,
            explicitFile,
            "default",
            TestContext.Current.CancellationToken);

        // Assert: the explicit file was used, and its directory is the root
        Assert.True(result.Succeeded);
        Assert.NotNull(result.Settings);
        Assert.Multiple(
            () => Assert.Equal(RuleLevel.Warning, result.Settings.GetRule("line-length").Level),
            () => Assert.Equal(directory.Combine("conf"), result.SettingsRoot),
            () => Assert.Equal(explicitFile, result.ConfigFile),
            () => Assert.Empty(result.Diagnostics));
    }

    /// <summary>
    ///     Validates that inline data wins over a discoverable file, with the working directory as the root.
    /// </summary>
    [Fact]
    public async Task SettingsResolver_ResolveAsync_ConfigData_WinsOverDiscoveredFile()
    {
        // Arrange: a discoverable configuration that disables line-length
        using var directory = new TempDirectory();
        directory.WriteFile(".yamllint.yaml", "extends: default\nrules:\n  line-length: disable\n");

        // Act: resolve with the relaxed preset as data
        var result = await SettingsResolver.ResolveAsync(
            directory.Path,
            configData: "relaxed",
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert: the preset applies, the root is the working directory, and no file was used
        Assert.True(result.Succeeded);
        Assert.NotNull(result.Settings);
        Assert.Multiple(
            () => Assert.True(result.Settings.GetRule("line-length").Enabled),
            () => Assert.Equal(RuleLevel.Warning, result.Settings.GetRule("line-length").Level),
            () => Assert.Equal(directory.Path, result.SettingsRoot),
            () => Assert.Null(result.ConfigFile));
    }

    /// <summary>
    ///     Validates that errors in inline data are returned as diagnostics that name the data source.
    /// </summary>
    [Fact]
    public async Task SettingsResolver_ResolveAsync_InvalidConfigData_ReturnsDiagnosticsWithoutSettings()
    {
        // Arrange: data with an unknown rule
        using var directory = new TempDirectory();

        // Act: resolve
        var result = await SettingsResolver.ResolveAsync(
            directory.Path,
            configData: "{rules: {no-such-rule: enable}}",
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert: no settings, one diagnostic from the data source, and the root is still set
        Assert.False(result.Succeeded);
        Assert.Null(result.Settings);
        Assert.Multiple(
            () => Assert.Single(result.Diagnostics),
            () => Assert.Equal("<config-data>", result.Diagnostics[0].FilePath),
            () => Assert.Equal(directory.Path, result.SettingsRoot));
    }

    /// <summary>
    ///     Validates that the nearest configuration file of a parent directory is discovered and that its
    ///     directory, not the working directory, is the settings root.
    /// </summary>
    [Fact]
    public async Task SettingsResolver_ResolveAsync_NoExplicitConfiguration_UsesNearestFileAndItsDirectory()
    {
        // Arrange: a configuration two levels above the working directory
        using var directory = new TempDirectory();
        var file = directory.WriteFile(".yamllint.yaml", "extends: relaxed\n");
        var working = directory.CreateDirectory("a/b");

        // Act: resolve from the nested directory
        var result = await SettingsResolver.ResolveAsync(working, cancellationToken: TestContext.Current.CancellationToken);

        // Assert: the parent's file applies and its directory is the root
        Assert.True(result.Succeeded);
        Assert.NotNull(result.Settings);
        Assert.Multiple(
            () => Assert.Equal(RuleLevel.Warning, result.Settings.GetRule("line-length").Level),
            () => Assert.Equal(directory.Path, result.SettingsRoot),
            () => Assert.Equal(file, result.ConfigFile));
    }

    /// <summary>
    ///     Validates that errors in a discovered file are named with the full path of the file.
    /// </summary>
    [Fact]
    public async Task SettingsResolver_ResolveAsync_ErrorsInDiscoveredFile_NameTheFullPath()
    {
        // Arrange: a discoverable configuration with an unknown key
        using var directory = new TempDirectory();
        var file = directory.WriteFile(".yamllint", "no-such-key: 1\n");

        // Act: resolve
        var result = await SettingsResolver.ResolveAsync(directory.Path, cancellationToken: TestContext.Current.CancellationToken);

        // Assert: the diagnostic names the file by its full path, with a position
        Assert.False(result.Succeeded);
        Assert.Null(result.Settings);
        Assert.Multiple(
            () => Assert.Single(result.Diagnostics),
            () => Assert.Equal(file, result.Diagnostics[0].FilePath),
            () => Assert.Equal(1, result.Diagnostics[0].Line),
            () => Assert.Equal(directory.Path, result.SettingsRoot));
    }

    /// <summary>
    ///     Validates that the default settings apply when no configuration is given or found, and that a
    ///     relative working directory is resolved to a full path.
    /// </summary>
    [Fact]
    public async Task SettingsResolver_ResolveAsync_NothingFound_UsesDefaultsAndWorkingDirectoryRoot()
    {
        // Arrange: an empty directory, on a machine where no parent holds a configuration
        using var directory = new TempDirectory();
        var parent = Path.GetDirectoryName(directory.Path);
        while (parent is not null)
        {
            Assert.SkipWhen(
                SettingsLocator.FileNames.Any(name => File.Exists(Path.Combine(parent, name))),
                "A parent of the temporary folder holds a yamllint configuration.");
            parent = Path.GetDirectoryName(parent);
        }

        // Act: resolve from the directory, given as a relative path
        var relative = Path.GetRelativePath(Directory.GetCurrentDirectory(), directory.Path);
        var result = await SettingsResolver.ResolveAsync(relative, cancellationToken: TestContext.Current.CancellationToken);

        // Assert: the defaults apply and the root is the full path of the directory
        Assert.True(result.Succeeded);
        Assert.NotNull(result.Settings);
        Assert.Multiple(
            () => Assert.Equal(RuleLevel.Error, result.Settings.GetRule("line-length").Level),
            () => Assert.Equal(directory.Path, result.SettingsRoot),
            () => Assert.Null(result.ConfigFile),
            () => Assert.Empty(result.Diagnostics));
    }

    /// <summary>
    ///     Validates that a missing or unusable explicit file is a diagnostic, not an exception.
    /// </summary>
    /// <param name="name">The name of the file, relative to the temporary folder; a null character makes the path invalid.</param>
    [Theory]
    [InlineData("missing.yaml")]
    [InlineData("bad\0name.yaml")]
    public async Task SettingsResolver_ResolveAsync_UnreadableExplicitFile_ReturnsDiagnostic(string name)
    {
        // Arrange: a path that does not exist or is not valid
        using var directory = new TempDirectory();
        var path = Path.Combine(directory.Path, name);

        // Act: resolve
        var result = await SettingsResolver.ResolveAsync(
            directory.Path,
            path,
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert: one diagnostic that names the file as given, and a usable root
        Assert.False(result.Succeeded);
        Assert.Null(result.Settings);
        Assert.Multiple(
            () => Assert.Single(result.Diagnostics),
            () => Assert.Equal(path, result.Diagnostics[0].FilePath),
            () => Assert.Equal(path, result.ConfigFile),
            () => Assert.False(string.IsNullOrEmpty(result.SettingsRoot)));
    }

    /// <summary>
    ///     Validates that invalid arguments are rejected by the call itself.
    /// </summary>
    [Fact]
    public void SettingsResolver_ResolveAsync_InvalidArguments_ThrowFromTheCall()
    {
        // Arrange and act and assert: a null or empty working directory and an empty file are rejected
        var token = TestContext.Current.CancellationToken;
        Assert.Throws<ArgumentNullException>(() => { _ = SettingsResolver.ResolveAsync(null!, cancellationToken: token); });
        Assert.Throws<ArgumentException>(() => { _ = SettingsResolver.ResolveAsync(string.Empty, cancellationToken: token); });
        Assert.Throws<ArgumentException>(() => { _ = SettingsResolver.ResolveAsync(".", string.Empty, cancellationToken: token); });
    }

    /// <summary>
    ///     Validates that a canceled token cancels the resolution.
    /// </summary>
    [Fact]
    public async Task SettingsResolver_ResolveAsync_CanceledToken_ThrowsOperationCanceledException()
    {
        // Arrange: a token that is already canceled
        using var directory = new TempDirectory();
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        // Act and assert: the returned task is canceled
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => SettingsResolver.ResolveAsync(directory.Path, cancellationToken: source.Token));
    }
}
