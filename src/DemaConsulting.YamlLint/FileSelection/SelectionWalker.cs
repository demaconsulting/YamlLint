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

namespace DemaConsulting.YamlLint.FileSelection;

/// <summary>
///     The state of one file selection run: it walks the requested paths and collects files and failures.
/// </summary>
/// <remarks>
///     A walker is created for one call of <see cref="FileSelector.Select"/> and is used by one thread. It
///     holds the results that it collects, so it is not reusable and not safe for concurrent use.
/// </remarks>
internal sealed class SelectionWalker
{
    /// <summary>
    ///     The directory that relative arguments and display paths are relative to.
    /// </summary>
    private readonly string _workingDirectory;

    /// <summary>
    ///     The directory that the patterns are relative to.
    /// </summary>
    private readonly string _root;

    /// <summary>
    ///     The patterns that name the files to select when walking.
    /// </summary>
    private readonly IgnorePatternSet _yamlFiles;

    /// <summary>
    ///     The patterns of the files and directories that are not selected.
    /// </summary>
    private readonly IgnorePatternSet _ignore;

    /// <summary>
    ///     Whether a directory that the ignore patterns ignore can be skipped without looking inside.
    /// </summary>
    private readonly bool _canPrune;

    /// <summary>
    ///     The token that cancels the walk.
    /// </summary>
    private readonly CancellationToken _cancellationToken;

    /// <summary>
    ///     The full paths that were already selected.
    /// </summary>
    private readonly HashSet<string> _seen;

    /// <summary>
    ///     The selected files in order.
    /// </summary>
    private readonly List<SelectedFile> _files = [];

    /// <summary>
    ///     The failures in the order found.
    /// </summary>
    private readonly List<FileFailure> _failures = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="SelectionWalker"/> class.
    /// </summary>
    /// <param name="workingDirectory">The absolute working directory.</param>
    /// <param name="root">The absolute directory that the patterns are relative to.</param>
    /// <param name="yamlFiles">The patterns that name the files to select when walking.</param>
    /// <param name="ignore">The patterns of the files and directories that are not selected.</param>
    /// <param name="cancellationToken">The token that cancels the walk.</param>
    public SelectionWalker(
        string workingDirectory,
        string root,
        IgnorePatternSet yamlFiles,
        IgnorePatternSet ignore,
        CancellationToken cancellationToken)
    {
        _workingDirectory = workingDirectory;
        _root = root;
        _yamlFiles = yamlFiles;
        _ignore = ignore;
        _canPrune = !ignore.HasNegation;
        _cancellationToken = cancellationToken;

        // File names are case-insensitive on Windows and macOS file systems by default
        var caseInsensitive = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS();
        _seen = new HashSet<string>(caseInsensitive ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
    }

    /// <summary>
    ///     Processes the requested paths in order.
    /// </summary>
    /// <param name="paths">The files and directories to select from; the working directory when empty.</param>
    /// <returns>The selected files and the failures.</returns>
    /// <exception cref="OperationCanceledException">Thrown when the cancellation token is canceled.</exception>
    public FileSelectionResult Run(IReadOnlyList<string> paths)
    {
        IReadOnlyList<string> requested = paths.Count == 0 ? [_workingDirectory] : paths;
        foreach (var path in requested)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            ProcessPath(path);
        }

        // The result copies the lists, so the walker keeps no way to change a result that it returned
        return new FileSelectionResult(_files, _failures);
    }

    /// <summary>
    ///     Converts a path to a text with <c>/</c> as the only separator.
    /// </summary>
    /// <param name="path">The path in the notation of the operating system.</param>
    /// <returns>The path with <c>/</c> separators.</returns>
    private static string WithForwardSlashes(string path) =>
        path.Replace(Path.DirectorySeparatorChar, '/').Replace(Path.AltDirectorySeparatorChar, '/');

    /// <summary>
    ///     Determines whether a relative path leaves the directory that it is relative to.
    /// </summary>
    /// <param name="relative">The result of <see cref="Path.GetRelativePath(string, string)"/>.</param>
    /// <returns><see langword="true"/> when the path is outside; otherwise <see langword="false"/>.</returns>
    private static bool IsOutside(string relative) =>
        Path.IsPathRooted(relative)
        || relative == ".."
        || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
        || relative.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal);

    /// <summary>
    ///     Processes one requested path.
    /// </summary>
    /// <param name="path">The path as the caller gave it.</param>
    /// <remarks>
    ///     A path that cannot be normalized (<see cref="ArgumentException"/>, <see cref="NotSupportedException"/>,
    ///     or <see cref="PathTooLongException"/>) is added to the failures instead of throwing.
    /// </remarks>
    private void ProcessPath(string path)
    {
        string full;
        try
        {
            full = Path.GetFullPath(path, _workingDirectory);
            full = Path.TrimEndingDirectorySeparator(full);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            _failures.Add(new FileFailure(path, $"invalid path: {exception.Message}"));
            return;
        }

        if (File.Exists(full))
        {
            AddFile(full, IsInsideRoot(full) ? _ignore : null);
        }
        else if (Directory.Exists(full))
        {
            WalkRequestedDirectory(full);
        }
        else
        {
            _failures.Add(new FileFailure(path, "no such file or directory"));
        }
    }

    /// <summary>
    ///     Determines whether a full path is inside the root.
    /// </summary>
    /// <param name="full">The absolute path.</param>
    /// <returns><see langword="true"/> when the path is inside the root; otherwise <see langword="false"/>.</returns>
    private bool IsInsideRoot(string full) => !IsOutside(Path.GetRelativePath(_root, full));

    /// <summary>
    ///     Adds a file when it is not ignored and was not selected before.
    /// </summary>
    /// <param name="full">The absolute path of the file.</param>
    /// <param name="ignore">The patterns that apply to the file, or <see langword="null"/> when none apply.</param>
    private void AddFile(string full, IgnorePatternSet? ignore)
    {
        if (ignore is not null && ignore.IsIgnored(WithForwardSlashes(Path.GetRelativePath(_root, full))))
        {
            return;
        }

        if (_seen.Add(full))
        {
            _files.Add(new SelectedFile(full, DisplayPath(full)));
        }
    }

    /// <summary>
    ///     Computes the path to show to users for a file.
    /// </summary>
    /// <param name="full">The absolute path of the file.</param>
    /// <returns>The path relative to the working directory, or the absolute path when outside it; with <c>/</c> separators.</returns>
    private string DisplayPath(string full)
    {
        var relative = Path.GetRelativePath(_workingDirectory, full);
        return WithForwardSlashes(IsOutside(relative) ? full : relative);
    }

    /// <summary>
    ///     Walks a directory that the caller named and selects the files in it.
    /// </summary>
    /// <param name="directory">The absolute path of the directory.</param>
    private void WalkRequestedDirectory(string directory)
    {
        if (IsPruned(directory))
        {
            return;
        }

        // Order by the path below the requested directory, whatever the root is, so that the order is stable
        var found = new List<(string Sort, string Full)>();
        Walk(directory, directory, found);
        AddFound(found);
    }

    /// <summary>
    ///     Adds the files that a walk collected, in the order of their sort keys, checking the cancellation
    ///     token before each file so that a cancellation during this phase is not missed.
    /// </summary>
    /// <param name="found">The sort key (the path below the requested directory) and the full path of each file.</param>
    /// <exception cref="OperationCanceledException">Thrown when the cancellation token is canceled.</exception>
    internal void AddFound(List<(string Sort, string Full)> found)
    {
        foreach (var (_, full) in found.OrderBy(f => f.Sort, StringComparer.Ordinal))
        {
            _cancellationToken.ThrowIfCancellationRequested();

            // The patterns were already applied while walking
            AddFile(full, null);
        }
    }

    /// <summary>
    ///     Determines whether a directory is ignored and can be skipped entirely. A directory outside the
    ///     root is never ignored, and nothing is skipped when a negation could re-include a file inside.
    /// </summary>
    /// <param name="directory">The absolute path of the directory.</param>
    /// <returns><see langword="true"/> when the directory is skipped; otherwise <see langword="false"/>.</returns>
    private bool IsPruned(string directory)
    {
        if (!_canPrune)
        {
            return false;
        }

        var relative = Path.GetRelativePath(_root, directory);
        return !IsOutside(relative) && relative != "." && _ignore.IsIgnored(WithForwardSlashes(relative), true);
    }

    /// <summary>
    ///     Walks one directory recursively and collects the files to select.
    /// </summary>
    /// <param name="directory">The absolute path of the directory.</param>
    /// <param name="requested">The absolute path of the directory that the caller named, which the walk started in.</param>
    /// <param name="found">The list that receives the sort key and full path of the files.</param>
    private void Walk(string directory, string requested, List<(string Sort, string Full)> found)
    {
        _cancellationToken.ThrowIfCancellationRequested();
        List<FileSystemInfo> entries;
        try
        {
            entries = [.. new DirectoryInfo(directory).EnumerateFileSystemInfos()];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _failures.Add(new FileFailure(directory, $"cannot read directory: {exception.Message}"));
            return;
        }

        foreach (var entry in entries)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            if (entry is DirectoryInfo subdirectory)
            {
                // Following symbolic links could leave the tree or loop
                if (subdirectory.LinkTarget is null && !IsPruned(subdirectory.FullName))
                {
                    Walk(subdirectory.FullName, requested, found);
                }
            }
            else
            {
                CollectFile(entry.FullName, requested, found);
            }
        }
    }

    /// <summary>
    ///     Collects a file when it matches the YAML file patterns and is not ignored. Inside the root the
    ///     patterns are relative to the root; outside it, the file patterns are relative to the requested
    ///     directory and the ignore patterns do not apply.
    /// </summary>
    /// <param name="full">The absolute path of the file.</param>
    /// <param name="requested">The absolute path of the directory that the caller named.</param>
    /// <param name="found">The list that receives the sort key and full path of the file.</param>
    private void CollectFile(string full, string requested, List<(string Sort, string Full)> found)
    {
        var fromRoot = Path.GetRelativePath(_root, full);
        var inside = !IsOutside(fromRoot);
        var relative = WithForwardSlashes(inside ? fromRoot : Path.GetRelativePath(requested, full));
        if (_yamlFiles.IsIgnored(relative) && !(inside && _ignore.IsIgnored(relative)))
        {
            found.Add((WithForwardSlashes(Path.GetRelativePath(requested, full)), full));
        }
    }
}
