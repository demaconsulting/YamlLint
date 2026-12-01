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
///     Selects the files to lint from the paths that a user gave.
/// </summary>
/// <remarks>
///     <para>
///         A path that names a file selects that file whether or not it matches the YAML file patterns, but
///         the ignore patterns still apply. A path that names a directory is walked recursively, including
///         hidden directories (so that <c>.github</c> is linted). A directory that is named explicitly is
///         walked even when it is itself a symbolic link, because the user chose it; a symbolic link to a
///         directory that is found while walking is not followed, so that a walk cannot leave the tree or
///         loop. A directory that the ignore patterns ignore is not entered; but when the ignore
///         patterns contain a negation, no directory is skipped, so that a negation can re-include a file
///         below an ignored directory. A file found by walking is selected when its path relative to the root matches the
///         YAML file patterns and is not ignored. A path that does not exist, or is not valid (it has characters
///         that the operating system rejects, uses a syntax that it does not support, or is too long), is
///         reported as a failure instead of an exception, and the remaining paths are still processed; so is a directory whose entries cannot be
///         listed. The selector never opens a file: whether a selected file can be read is found by the caller
///         that reads it.
///     </para>
///     <para>
///         The order is deterministic and does not depend on the operating system or the file system: the
///         paths are processed in argument order, the files found below a directory are ordered by their
///         relative path with ordinal comparison, and a file reached more than once is selected once, at
///         its first position. Files outside the root are matched against the walked directory instead and
///         are never ignored.
///     </para>
///     <para>
///         <see cref="Select"/> is stateless and safe for concurrent use. It is synchronous, performs file
///         system reads, and checks the cancellation token between directories and between files.
///     </para>
/// </remarks>
public static class FileSelector
{
    /// <summary>
    ///     Selects the files to lint.
    /// </summary>
    /// <param name="request">What to select from and which patterns to apply. Must not be <see langword="null"/>.</param>
    /// <param name="cancellationToken">A token that cancels the selection between directories and files.</param>
    /// <returns>The selected files in order and the paths that failed.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is canceled.</exception>
    public static FileSelectionResult Select(FileSelectionRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // The lists and the ignore set of the request cannot be null: the request rejects that when they are assigned
        var workingDirectory = Path.GetFullPath(request.WorkingDirectory ?? Directory.GetCurrentDirectory());
        var root = Path.GetFullPath(request.Root ?? workingDirectory, workingDirectory);
        var walker = new SelectionWalker(
            workingDirectory,
            root,
            IgnorePatternSet.Parse(request.YamlFiles),
            request.Ignore,
            cancellationToken);
        return walker.Run(request.Paths);
    }
}
