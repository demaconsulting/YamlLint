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

namespace DemaConsulting.YamlLint.Tests.TestSupport;

/// <summary>
///     A temporary directory for tests that is created on construction and deleted, with everything in it,
///     on disposal.
/// </summary>
/// <remarks>
///     Every instance uses its own unique directory below the system temporary folder, so tests that use it
///     can run in parallel without affecting each other. The path is resolved to its full form so that
///     comparisons with paths that the library returns are not affected by short names or links.
/// </remarks>
internal sealed class TempDirectory : IDisposable
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="TempDirectory"/> class and creates the directory.
    /// </summary>
    public TempDirectory()
    {
        Path = System.IO.Path.GetFullPath(
            System.IO.Path.Combine(System.IO.Path.GetTempPath(), "yamllint-test-" + Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(Path);
    }

    /// <summary>
    ///     Gets the full path of the directory.
    /// </summary>
    public string Path { get; }

    /// <summary>
    ///     Combines the directory with a relative path that uses <c>/</c> as separator.
    /// </summary>
    /// <param name="relativePath">The relative path.</param>
    /// <returns>The full path.</returns>
    public string Combine(string relativePath) =>
        System.IO.Path.Combine(Path, relativePath.Replace('/', System.IO.Path.DirectorySeparatorChar));

    /// <summary>
    ///     Creates a directory, including its parents.
    /// </summary>
    /// <param name="relativePath">The path relative to this directory, with <c>/</c> as separator.</param>
    /// <returns>The full path of the directory.</returns>
    public string CreateDirectory(string relativePath)
    {
        var full = Combine(relativePath);
        Directory.CreateDirectory(full);
        return full;
    }

    /// <summary>
    ///     Writes a text file as UTF-8 without a byte order mark, creating the parent directories.
    /// </summary>
    /// <param name="relativePath">The path relative to this directory, with <c>/</c> as separator.</param>
    /// <param name="content">The content of the file; empty by default.</param>
    /// <returns>The full path of the file.</returns>
    public string WriteFile(string relativePath, string content = "")
    {
        var full = Combine(relativePath);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
        return full;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // Cleanup is best effort: a failure to delete a temporary folder must not fail a test
        try
        {
            Directory.Delete(Path, true);
        }
        catch (IOException)
        {
            // Ignored: the operating system removes temporary files eventually
        }
        catch (UnauthorizedAccessException)
        {
            // Ignored: see above
        }
    }
}
