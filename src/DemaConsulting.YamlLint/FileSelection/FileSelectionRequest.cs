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

using System.Collections.ObjectModel;

namespace DemaConsulting.YamlLint.FileSelection;

/// <summary>
///     The input of file selection: which paths to look at and which files to select or ignore.
/// </summary>
/// <remarks>
///     The request is immutable and safe for concurrent use: the lists that are assigned to
///     <see cref="Paths"/> and <see cref="YamlFiles"/> are copied when they are assigned, so changing the
///     caller's list afterwards does not change the request, and the lists that the properties return
///     are read-only.
/// </remarks>
public sealed record FileSelectionRequest
{
    /// <summary>
    ///     The private copy of <see cref="Paths"/>.
    /// </summary>
    private readonly IReadOnlyList<string> _paths = Array.AsReadOnly<string>([]);

    /// <summary>
    ///     The private copy of <see cref="YamlFiles"/>.
    /// </summary>
    private readonly IReadOnlyList<string> _yamlFiles = Array.AsReadOnly<string>([]);

    /// <summary>
    ///     The private reference to <see cref="Ignore"/>.
    /// </summary>
    private readonly IgnorePatternSet _ignore = IgnorePatternSet.Empty;

    /// <summary>
    ///     Gets the files and directories to select from, as the user gave them: absolute, or relative to
    ///     <see cref="WorkingDirectory"/>. An empty list selects from <see cref="WorkingDirectory"/> itself.
    ///     A directory that is named here is walked even when it is a symbolic link; only the symbolic links
    ///     to directories that are found below it are not followed. A path that is not valid (rejected
    ///     characters, an unsupported syntax, or too long) is reported as a failure of the selection. The
    ///     list is a read-only copy of the list that was assigned.
    /// </summary>
    /// <exception cref="ArgumentNullException">Thrown when the list that is assigned, or an element of it, is <see langword="null"/>.</exception>
    public IReadOnlyList<string> Paths
    {
        get => _paths;
        init => _paths = Copy(value);
    }

    /// <summary>
    ///     Gets the directory that relative paths and display paths are relative to; the current directory
    ///     when <see langword="null"/>.
    /// </summary>
    public string? WorkingDirectory { get; init; }

    /// <summary>
    ///     Gets the directory that <see cref="YamlFiles"/> and <see cref="Ignore"/> patterns are relative
    ///     to, normally the directory of the configuration file; <see cref="WorkingDirectory"/> when
    ///     <see langword="null"/>. A file outside the root is never ignored.
    /// </summary>
    public string? Root { get; init; }

    /// <summary>
    ///     Gets the patterns, in the syntax of <see cref="IgnorePatternSet"/>, that name the files to select
    ///     when walking a directory. A file that is named explicitly is selected whether or not it matches.
    ///     The list is a read-only copy of the list that was assigned.
    /// </summary>
    /// <exception cref="ArgumentNullException">Thrown when the list that is assigned, or an element of it, is <see langword="null"/>.</exception>
    public required IReadOnlyList<string> YamlFiles
    {
        get => _yamlFiles;
        init => _yamlFiles = Copy(value);
    }

    /// <summary>
    ///     Gets the patterns of the files and directories that are not selected, not even when named
    ///     explicitly. The set is immutable.
    /// </summary>
    /// <exception cref="ArgumentNullException">Thrown when the value that is assigned is <see langword="null"/>.</exception>
    public IgnorePatternSet Ignore
    {
        get => _ignore;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            _ignore = value;
        }
    }

    /// <summary>
    ///     Copies a list into a read-only list that the caller cannot reach.
    /// </summary>
    /// <param name="values">The list to copy. Must not be <see langword="null"/> or contain <see langword="null"/>.</param>
    /// <returns>The read-only copy.</returns>
    private static ReadOnlyCollection<string> Copy(IReadOnlyList<string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var copy = values.ToArray();
        if (Array.IndexOf(copy, null) >= 0)
        {
            throw new ArgumentNullException(nameof(values), "A list must not contain null.");
        }

        return Array.AsReadOnly(copy);
    }
}
