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

namespace DemaConsulting.YamlLint.Fixing;

/// <summary>
///     A request to fix a set of files: the settings and the paths, like a request to lint them, and how the
///     fixes are applied.
/// </summary>
/// <remarks>
///     The paths, the working directory, and the root of the settings mean the same as in
///     <c>LintFilesRequest</c>. The request is an immutable record and safe for concurrent use; the list of
///     paths is a read-only copy.
/// </remarks>
public sealed record FixFilesRequest
{
    /// <summary>
    ///     The paths to fix; a read-only copy.
    /// </summary>
    private readonly IReadOnlyList<string> _paths = Array.AsReadOnly<string>([]);

    /// <summary>
    ///     Gets the settings that select and configure the rules, and the files. Required.
    /// </summary>
    public required YamlLintSettings Settings { get; init; }

    /// <summary>
    ///     Gets the files and folders to fix, in the order to process them; empty means the working directory.
    /// </summary>
    /// <exception cref="ArgumentNullException">Thrown when the value, or one of its elements, is <see langword="null"/>.</exception>
    public IReadOnlyList<string> Paths
    {
        get => _paths;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            var copy = value.ToArray();
            if (Array.IndexOf(copy, null) >= 0)
            {
                throw new ArgumentNullException(nameof(value), "A path must not be null.");
            }

            _paths = Array.AsReadOnly(copy);
        }
    }

    /// <summary>
    ///     Gets the directory that relative paths are relative to; <see langword="null"/> means the current directory.
    /// </summary>
    public string? WorkingDirectory { get; init; }

    /// <summary>
    ///     Gets the directory that the ignore patterns of the settings are relative to, normally the directory of
    ///     the configuration file; <see langword="null"/> means the working directory.
    /// </summary>
    public string? SettingsRoot { get; init; }

    /// <summary>
    ///     Gets the options of the run. The default is <see cref="FixOptions.Default"/>.
    /// </summary>
    public FixOptions Options { get; init; } = FixOptions.Default;

    /// <summary>
    ///     Gets a value that tells whether the fixed files are written. The default is <see langword="true"/>;
    ///     with <see langword="false"/> the run is a dry run that leaves every file as it is and still reports
    ///     the fixed text of each file.
    /// </summary>
    public bool WriteChanges { get; init; } = true;
}
