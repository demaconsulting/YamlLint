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

namespace DemaConsulting.YamlLint.Configuration;

/// <summary>
///     Finds the configuration file that applies to a directory.
/// </summary>
/// <remarks>
///     <para>
///         The search starts in the given directory and moves up through its parents to the file system root.
///         In each directory the names in <see cref="FileNames"/> are tried in that order, so a directory that
///         has both <c>.yamllint</c> and <c>.yamllint.yaml</c> uses <c>.yamllint</c>; the nearest directory
///         that has any of them wins. Unlike yamllint, the search does not stop at the user's home directory,
///         and the <c>YAMLLINT_CONFIG_FILE</c> environment variable and the user-level configuration are not
///         consulted.
///     </para>
///     <para>
///         The class is stateless and safe for concurrent use. It only checks whether files exist, is
///         synchronous, and is not cancelable; a search is bounded by the depth of the directory.
///     </para>
/// </remarks>
public static class SettingsLocator
{
    /// <summary>
    ///     The names of configuration files, in the order they are tried within one directory.
    /// </summary>
    private static readonly string[] Names = [".yamllint", ".yamllint.yaml", ".yamllint.yml"];

    /// <summary>
    ///     Gets the file names that are recognized as configuration files, in the order they are tried within
    ///     one directory. The list is a read-only wrapper, so a caller cannot change the search order by
    ///     casting it to an array.
    /// </summary>
    public static IReadOnlyList<string> FileNames { get; } = Array.AsReadOnly(Names);

    /// <summary>
    ///     Finds the nearest configuration file, starting at a directory and moving up through its parents.
    /// </summary>
    /// <param name="startDirectory">The directory to start in. A relative path is resolved against the current directory. Must not be <see langword="null"/> or empty.</param>
    /// <returns>
    ///     The full path of the configuration file that was found, or <see langword="null"/> when there is none,
    ///     when the directory does not exist, or when the path is not valid.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="startDirectory"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="startDirectory"/> is empty.</exception>
    public static string? Find(string startDirectory)
    {
        ArgumentException.ThrowIfNullOrEmpty(startDirectory);

        string? directory;
        try
        {
            directory = Path.GetFullPath(startDirectory);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            // A path that cannot be resolved cannot hold a configuration
            return null;
        }

        // A directory that does not exist has no configuration; its existing parents are not searched
        if (!Directory.Exists(directory))
        {
            return null;
        }

        while (directory is not null)
        {
            foreach (var name in Names)
            {
                var candidate = Path.Combine(directory, name);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            directory = Path.GetDirectoryName(directory);
        }

        return null;
    }
}
