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

namespace DemaConsulting.YamlLint.Verify.Cli;

/// <summary>
///     Finds the YAML files to verify: directories, files and the DEMA repositories.
/// </summary>
/// <remarks>
///     <para>
///         A file is a YAML file when its extension is <c>.yaml</c> or <c>.yml</c>. Folders that hold generated or
///         third-party content are skipped wherever they occur below the root of a directory argument or
///         repository: <c>generated</c>, <c>node_modules</c>, <c>bin</c>, <c>obj</c>, <c>.git</c>, <c>.venv</c>,
///         <c>.clones</c> (the corpus fetch clones), <c>TestResults</c> and <c>.agent-logs</c>. The root itself is
///         never judged, so the corpus folder can be named as the argument. Directory links are not followed.
///     </para>
///     <para>
///         The class only enumerates; it never opens a file. Stateless and thread-safe.
///     </para>
/// </remarks>
internal static class InputFiles
{
    /// <summary>
    ///     The names of the folders that are never searched (compared ignoring case).
    /// </summary>
    internal static readonly string[] ExcludedFolders =
        ["generated", "node_modules", "bin", "obj", ".git", ".venv", ".corpus", ".clones", "TestResults", ".agent-logs"];

    /// <summary>
    ///     How deep below the DEMA root a repository is looked for.
    /// </summary>
    private const int MaxRepositoryDepth = 4;

    /// <summary>
    ///     The seed of the sample, fixed so that a sample can be repeated.
    /// </summary>
    private const int SampleSeed = 20260101;

    /// <summary>
    ///     Selects the files of a run.
    /// </summary>
    /// <param name="options">The command line. Must not be null.</param>
    /// <param name="baseDirectory">The directory that relative arguments are resolved against. Must not be null.</param>
    /// <returns>Distinct full paths in ordinal order, after the <c>--only</c> filter.</returns>
    /// <exception cref="UsageException">Thrown when an argument or the DEMA root does not exist.</exception>
    public static IReadOnlyList<string> Select(VerifyOptions options, string baseDirectory)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(baseDirectory);

        var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var argument in options.Paths)
        {
            var full = Path.GetFullPath(Path.Combine(baseDirectory, argument));
            if (Directory.Exists(full))
            {
                found.UnionWith(Walk(full));
            }
            else if (File.Exists(full))
            {
                // A named file is verified whatever its extension
                found.Add(full);
            }
            else
            {
                throw new UsageException($"'{argument}' is neither a directory nor a file.");
            }
        }

        if (options.Dema)
        {
            foreach (var repository in FindRepositories(options.DemaRoot))
            {
                found.UnionWith(Walk(repository));
            }
        }

        return Filter(found.Order(StringComparer.Ordinal).ToList(), options.Only, baseDirectory);
    }

    /// <summary>
    ///     Keeps the files whose display path contains one of the texts.
    /// </summary>
    /// <param name="files">The full paths. Must not be null.</param>
    /// <param name="only">The texts; none keeps every file. Must not be null.</param>
    /// <param name="baseDirectory">The directory the display path is relative to. Must not be null.</param>
    /// <returns>The files that match, in the order given.</returns>
    public static IReadOnlyList<string> Filter(IReadOnlyList<string> files, IReadOnlyList<string> only, string baseDirectory)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(only);
        ArgumentNullException.ThrowIfNull(baseDirectory);
        if (only.Count == 0)
        {
            return files;
        }

        return
        [
            .. files.Where(file =>
            {
                var shown = Reporting.DisplayPath.Of(file, baseDirectory);
                return only.Any(text => shown.Contains(text, StringComparison.OrdinalIgnoreCase));
            })
        ];
    }

    /// <summary>
    ///     Picks a deterministic subset of files.
    /// </summary>
    /// <param name="files">The files in ordinal order. Must not be null.</param>
    /// <param name="count">The size of the subset; at least the number of files means all of them.</param>
    /// <returns>The subset in ordinal order; the same input and count always give the same subset.</returns>
    public static IReadOnlyList<string> Sample(IReadOnlyList<string> files, int count)
    {
        ArgumentNullException.ThrowIfNull(files);
        if (count >= files.Count)
        {
            return files;
        }

        // A seeded Fisher-Yates shuffle of the positions; the first count positions are kept. The seed makes the
        // sample repeatable, which is the point: the generator is not used for anything that needs to be unpredictable
        var positions = Enumerable.Range(0, files.Count).ToArray();
#pragma warning disable S2245
        var random = new Random(SampleSeed);
#pragma warning restore S2245
        for (var i = positions.Length - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (positions[i], positions[j]) = (positions[j], positions[i]);
        }

        return [.. positions.Take(count).Order().Select(position => files[position])];
    }

    /// <summary>
    ///     Finds the Git repositories below a root.
    /// </summary>
    /// <param name="root">The root directory.</param>
    /// <returns>The repository directories in ordinal order; a repository is not searched for further repositories.</returns>
    /// <exception cref="UsageException">Thrown when the root is not a directory.</exception>
    public static IReadOnlyList<string> FindRepositories(string root)
    {
        if (!Directory.Exists(root))
        {
            throw new UsageException($"The DEMA root '{root}' does not exist.");
        }

        var repositories = new List<string>();
        FindRepositories(Path.GetFullPath(root), 0, repositories);
        repositories.Sort(StringComparer.Ordinal);
        return repositories;
    }

    /// <summary>
    ///     Enumerates the YAML files below a directory, skipping the excluded folders and links.
    /// </summary>
    /// <param name="directory">The directory.</param>
    /// <returns>The full paths of the files, in no particular order.</returns>
    public static IEnumerable<string> Walk(string directory)
    {
        var pending = new Stack<string>();
        pending.Push(Path.GetFullPath(directory));
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            foreach (var file in SafeEnumerate(() => Directory.EnumerateFiles(current)).Where(IsYamlFile))
            {
                yield return file;
            }

            foreach (var child in SafeEnumerate(() => Directory.EnumerateDirectories(current)).Where(IsSearchable))
            {
                pending.Push(child);
            }
        }
    }

    /// <summary>
    ///     Determines whether a path names a YAML file by its extension.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> for <c>.yaml</c> and <c>.yml</c>, ignoring case.</returns>
    internal static bool IsYamlFile(string path)
    {
        var extension = Path.GetExtension(path);
        return extension.Equals(".yaml", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".yml", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Determines whether a directory is searched.
    /// </summary>
    /// <param name="directory">The full path of the directory.</param>
    /// <returns><see langword="false"/> for an excluded folder and for a link.</returns>
    private static bool IsSearchable(string directory)
    {
        if (ExcludedFolders.Contains(Path.GetFileName(directory), StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        try
        {
            return !new DirectoryInfo(directory).Attributes.HasFlag(FileAttributes.ReparsePoint);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    ///     Collects the repositories below a directory.
    /// </summary>
    /// <param name="directory">The directory.</param>
    /// <param name="depth">How far below the root the directory is.</param>
    /// <param name="repositories">Receives the repositories.</param>
    private static void FindRepositories(string directory, int depth, List<string> repositories)
    {
        // A directory with a .git entry (a folder, or a file for a worktree) is a repository
        var git = Path.Combine(directory, ".git");
        if (Directory.Exists(git) || File.Exists(git))
        {
            repositories.Add(directory);
            return;
        }

        if (depth >= MaxRepositoryDepth)
        {
            return;
        }

        foreach (var child in SafeEnumerate(() => Directory.EnumerateDirectories(directory)).Where(IsSearchable))
        {
            FindRepositories(child, depth + 1, repositories);
        }
    }

    /// <summary>
    ///     Enumerates entries, treating an unreadable directory as empty.
    /// </summary>
    /// <param name="enumerate">The enumeration.</param>
    /// <returns>The entries; none when the directory cannot be read.</returns>
    private static IEnumerable<string> SafeEnumerate(Func<IEnumerable<string>> enumerate)
    {
        try
        {
            return enumerate().ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
