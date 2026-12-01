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
using DemaConsulting.YamlLint.Fixing;

namespace DemaConsulting.YamlLint.Tests.Fixing;

/// <summary>
///     Unit tests for <see cref="FixFilesRequest"/>.
/// </summary>
public class FixFilesRequestTests
{
    /// <summary>
    ///     Validates the defaults of a request that only has settings.
    /// </summary>
    [Fact]
    public void FixFilesRequest_Defaults_AreWriteWithDefaultOptionsAndNoPaths()
    {
        // Arrange: no preparation is needed
        // Act: create a request with the required settings only
        var request = new FixFilesRequest { Settings = YamlLintSettings.Default };

        // Assert: files are written, the options are the default ones, and nothing else is set
        Assert.Multiple(
            () => Assert.True(request.WriteChanges),
            () => Assert.Same(FixOptions.Default, request.Options),
            () => Assert.Empty(request.Paths),
            () => Assert.Null(request.WorkingDirectory),
            () => Assert.Null(request.SettingsRoot),
            () => Assert.Same(YamlLintSettings.Default, request.Settings));
    }

    /// <summary>
    ///     Validates that every property of a request can be set.
    /// </summary>
    [Fact]
    public void FixFilesRequest_Properties_AreStored()
    {
        // Arrange: values for every property
        var options = new FixOptions { MaxPasses = 3 };

        // Act: create the request
        var request = new FixFilesRequest
        {
            Settings = YamlLintSettings.Relaxed,
            Paths = ["a.yaml", "dir"],
            WorkingDirectory = "work",
            SettingsRoot = "root",
            Options = options,
            WriteChanges = false
        };

        // Assert: the values are stored
        Assert.Multiple(
            () => Assert.Same(YamlLintSettings.Relaxed, request.Settings),
            () => Assert.Equal(["a.yaml", "dir"], request.Paths),
            () => Assert.Equal("work", request.WorkingDirectory),
            () => Assert.Equal("root", request.SettingsRoot),
            () => Assert.Same(options, request.Options),
            () => Assert.False(request.WriteChanges));
    }

    /// <summary>
    ///     Validates that the paths are copied, so that changing the source list afterwards does not change the request.
    /// </summary>
    [Fact]
    public void FixFilesRequest_Paths_AreCopiedAndReadOnly()
    {
        // Arrange: a mutable list of paths
        var paths = new List<string> { "a.yaml" };
        var request = new FixFilesRequest { Settings = YamlLintSettings.Default, Paths = paths };

        // Act: change the source list
        paths.Add("b.yaml");

        // Assert: the request still has one path, and the list cannot be changed through a cast
        Assert.Multiple(
            () => Assert.Equal(["a.yaml"], request.Paths),
            () => Assert.IsNotType<List<string>>(request.Paths),
            () => Assert.Throws<NotSupportedException>(() => ((IList<string>)request.Paths).Add("c.yaml")));
    }

    /// <summary>
    ///     Validates that a null list of paths and a null path are rejected.
    /// </summary>
    [Fact]
    public void FixFilesRequest_Paths_NullListOrNullElement_ThrowsArgumentNullException()
    {
        // Arrange: no preparation is needed
        // Act and assert: both are rejected when assigned
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => new FixFilesRequest { Settings = YamlLintSettings.Default, Paths = null! }),
            () => Assert.Throws<ArgumentNullException>(() => new FixFilesRequest { Settings = YamlLintSettings.Default, Paths = ["a.yaml", null!] }));
    }

    /// <summary>
    ///     Validates that a with expression changes a copy and keeps the original.
    /// </summary>
    [Fact]
    public void FixFilesRequest_With_ChangesCopyOnly()
    {
        // Arrange: a request that writes
        var original = new FixFilesRequest { Settings = YamlLintSettings.Default, Paths = ["a.yaml"] };

        // Act: create a dry run copy and a copy with other options
        var dryRun = original with { WriteChanges = false };
        var limited = original with { Options = new FixOptions { MaxPasses = 2 } };

        // Assert: the copies differ, share the paths, and the original is unchanged
        Assert.Multiple(
            () => Assert.False(dryRun.WriteChanges),
            () => Assert.True(original.WriteChanges),
            () => Assert.Equal(2, limited.Options.MaxPasses),
            () => Assert.Equal(10, original.Options.MaxPasses),
            () => Assert.Equal(original.Paths, dryRun.Paths),
            () => Assert.NotEqual(original, dryRun),
            () => Assert.Equal(original, original with { }));
    }
}
