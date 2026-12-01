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
///     The input of file selection: which paths to look at and which files to select or ignore.
/// </summary>
/// <remarks>
///     The request is immutable and safe for concurrent use.
/// </remarks>
public sealed record FileSelectionRequest
{
    /// <summary>
    ///     Gets the files and directories to select from, as the user gave them: absolute, or relative to
    ///     <see cref="WorkingDirectory"/>. An empty list selects from <see cref="WorkingDirectory"/> itself.
    /// </summary>
    public IReadOnlyList<string> Paths { get; init; } = [];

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
    /// </summary>
    public required IReadOnlyList<string> YamlFiles { get; init; }

    /// <summary>
    ///     Gets the patterns of the files and directories that are not selected, not even when named
    ///     explicitly.
    /// </summary>
    public IgnorePatternSet Ignore { get; init; } = IgnorePatternSet.Empty;
}
