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

namespace DemaConsulting.YamlLint.Linting;

/// <summary>
///     The input of <see cref="YamlLinter.LintFilesAsync"/>: the settings to apply and the paths to lint.
/// </summary>
/// <remarks>
///     The request is immutable and safe for concurrent use.
/// </remarks>
public sealed record LintFilesRequest
{
    /// <summary>
    ///     Gets the settings to apply: the YAML file patterns and ignore patterns that select the files, and
    ///     the rules to check.
    /// </summary>
    public required YamlLintSettings Settings { get; init; }

    /// <summary>
    ///     Gets the files and directories to lint, as the user gave them: absolute, or relative to
    ///     <see cref="WorkingDirectory"/>. An empty list lints <see cref="WorkingDirectory"/> itself.
    /// </summary>
    public IReadOnlyList<string> Paths { get; init; } = [];

    /// <summary>
    ///     Gets the directory that relative paths and the displayed file paths are relative to; the current
    ///     directory when <see langword="null"/>.
    /// </summary>
    public string? WorkingDirectory { get; init; }

    /// <summary>
    ///     Gets the directory that the ignore patterns of the settings are relative to, normally the
    ///     directory of the configuration file; <see cref="WorkingDirectory"/> when <see langword="null"/>.
    ///     A file outside this directory is never ignored.
    /// </summary>
    public string? SettingsRoot { get; init; }
}
