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
///     Unit tests for <see cref="SettingsLocator"/>.
/// </summary>
/// <remarks>
///     The tests build directory trees in a temporary folder. The search moves up to the file system root, so
///     a test that expects no result first checks that no parent of the temporary folder holds a
///     configuration and is skipped on a machine where one does.
/// </remarks>
[Collection("Sequential")]
public class SettingsLocatorTests
{
    /// <summary>
    ///     Validates that the recognized file names are the three yamllint names, in the order they are tried.
    /// </summary>
    [Fact]
    public void SettingsLocator_FileNames_AreTheThreeYamllintNamesInOrder()
    {
        // Arrange and act: read the names
        var names = SettingsLocator.FileNames;

        // Assert: the documented names in the documented order
        Assert.Equal([".yamllint", ".yamllint.yaml", ".yamllint.yml"], names);
    }

    /// <summary>
    ///     Validates that a configuration in the start directory is found.
    /// </summary>
    /// <param name="name">The file name.</param>
    [Theory]
    [InlineData(".yamllint")]
    [InlineData(".yamllint.yaml")]
    [InlineData(".yamllint.yml")]
    public void SettingsLocator_Find_FileInStartDirectory_ReturnsFullPath(string name)
    {
        // Arrange: a directory with one configuration
        using var directory = new TempDirectory();
        var expected = directory.WriteFile(name, "extends: default\n");

        // Act: search from that directory
        var found = SettingsLocator.Find(directory.Path);

        // Assert: the file is found
        Assert.Equal(expected, found);
    }

    /// <summary>
    ///     Validates that the search continues in the parent directories.
    /// </summary>
    [Fact]
    public void SettingsLocator_Find_FileInParent_ReturnsParentFile()
    {
        // Arrange: a configuration two levels above the start directory
        using var directory = new TempDirectory();
        var expected = directory.WriteFile(".yamllint.yaml");
        var start = directory.CreateDirectory("a/b");

        // Act: search from the nested directory
        var found = SettingsLocator.Find(start);

        // Assert: the parent's file is found
        Assert.Equal(expected, found);
    }

    /// <summary>
    ///     Validates that within one directory the names are tried in the documented order.
    /// </summary>
    [Fact]
    public void SettingsLocator_Find_SeveralNamesInOneDirectory_PrefersDocumentedOrder()
    {
        // Arrange: all three names in one directory
        using var directory = new TempDirectory();
        var yml = directory.WriteFile(".yamllint.yml");
        var yaml = directory.WriteFile(".yamllint.yaml");

        // Act and assert: yaml wins over yml; adding the bare name makes it win over both
        Assert.Equal(yaml, SettingsLocator.Find(directory.Path));
        var bare = directory.WriteFile(".yamllint");
        Assert.Equal(bare, SettingsLocator.Find(directory.Path));
        Assert.NotEqual(yml, bare);
    }

    /// <summary>
    ///     Validates that the nearest directory with a configuration wins over a farther one.
    /// </summary>
    [Fact]
    public void SettingsLocator_Find_NestedConfigurations_NearestWins()
    {
        // Arrange: a configuration at the top with a different name than the nested one
        using var directory = new TempDirectory();
        directory.WriteFile(".yamllint");
        var nearest = directory.WriteFile("sub/.yamllint.yml");

        // Act: search from the nested directory
        var found = SettingsLocator.Find(directory.Combine("sub"));

        // Assert: the nested file is found even though the parent's name has higher priority
        Assert.Equal(nearest, found);
    }

    /// <summary>
    ///     Validates that a directory with a configuration-like name is not mistaken for a file.
    /// </summary>
    [Fact]
    public void SettingsLocator_Find_DirectoryWithConfigurationName_IsNotAFile()
    {
        // Arrange: a directory named like a configuration, and the real file in the parent
        using var directory = new TempDirectory();
        var expected = directory.WriteFile(".yamllint.yml");
        directory.CreateDirectory("sub/.yamllint");

        // Act: search from the directory that holds the folder
        var found = SettingsLocator.Find(directory.Combine("sub"));

        // Assert: the folder is skipped and the parent's file is found
        Assert.Equal(expected, found);
    }

    /// <summary>
    ///     Validates that the search reports nothing when no configuration exists up to the root.
    /// </summary>
    [Fact]
    public void SettingsLocator_Find_NoConfiguration_ReturnsNull()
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

        // Act: search
        var found = SettingsLocator.Find(directory.Path);

        // Assert: nothing is found
        Assert.Null(found);
    }

    /// <summary>
    ///     Validates that a start directory that does not exist gives no result, even when a parent has a
    ///     configuration.
    /// </summary>
    [Fact]
    public void SettingsLocator_Find_MissingStartDirectory_ReturnsNull()
    {
        // Arrange: a configuration in the temporary folder and a start directory below it that is not created
        using var directory = new TempDirectory();
        directory.WriteFile(".yamllint");

        // Act: search from the missing directory
        var found = SettingsLocator.Find(directory.Combine("does/not/exist"));

        // Assert: nothing is found
        Assert.Null(found);
    }

    /// <summary>
    ///     Validates that a null start directory is a programming error.
    /// </summary>
    [Fact]
    public void SettingsLocator_Find_NullStartDirectory_ThrowsArgumentNullException()
    {
        // Arrange, act, and assert: null is rejected
        Assert.Throws<ArgumentNullException>(() => SettingsLocator.Find(null!));
    }

    /// <summary>
    ///     Validates that an empty start directory is a programming error.
    /// </summary>
    [Fact]
    public void SettingsLocator_Find_EmptyStartDirectory_ThrowsArgumentException()
    {
        // Arrange, act, and assert: the empty string is rejected with the argument exception itself
        var exception = Assert.ThrowsAny<ArgumentException>(() => SettingsLocator.Find(string.Empty));
        Assert.IsNotType<ArgumentNullException>(exception);
    }

    /// <summary>
    ///     Validates that a path that is not valid is simply not found, rather than being an error.
    /// </summary>
    [Fact]
    public void SettingsLocator_Find_InvalidPath_ReturnsNull()
    {
        // Arrange, act, and assert: a path with a null character cannot name a directory, so nothing is found
        Assert.Null(SettingsLocator.Find("bad\0path"));
    }

    /// <summary>
    ///     Validates that a relative start directory is resolved against the current directory and that the
    ///     full path of the file is returned.
    /// </summary>
    [Fact]
    public void SettingsLocator_Find_RelativeStartDirectory_ResolvesAgainstCurrentDirectory()
    {
        // Arrange: a configuration in a nested directory of the temporary folder, and a relative path to it
        using var directory = new TempDirectory();
        var expected = directory.WriteFile("sub/.yamllint.yaml");
        var relative = Path.GetRelativePath(Directory.GetCurrentDirectory(), directory.Combine("sub"));
        Assert.SkipWhen(Path.IsPathRooted(relative), "The temporary folder is on another drive than the current directory.");

        // Act: search from the relative path
        var found = SettingsLocator.Find(relative);

        // Assert: the full path of the file is returned
        Assert.Equal(expected, found);
        Assert.True(Path.IsPathRooted(found));
    }

    /// <summary>
    ///     Validates that the list of recognized names cannot be used to change the search order.
    /// </summary>
    [Fact]
    public void SettingsLocator_FileNames_CastToMutableCollection_CannotChangeSearch()
    {
        // Arrange: a directory with two configurations
        using var directory = new TempDirectory();
        var bare = directory.WriteFile(".yamllint");
        directory.WriteFile(".yamllint.yaml");

        // Act: try to change the list through every mutable interface it offers
        Assert.IsNotType<string[]>(SettingsLocator.FileNames);
        var asList = Assert.IsType<IList<string>>(SettingsLocator.FileNames, exactMatch: false);
        Assert.True(asList.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => asList[0] = ".yamllint.yaml");

        // Assert: the search order is unchanged
        Assert.Equal(bare, SettingsLocator.Find(directory.Path));
        Assert.Equal(".yamllint", SettingsLocator.FileNames[0]);
    }
}
