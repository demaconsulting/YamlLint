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
///     Which files a lint run looks at: <c>FileSelector</c>, which turns the files and folders a user names into the
///     list of YAML files, and <c>IgnorePatternSet</c>, the gitignore-style patterns that exclude paths. You rarely
///     need this namespace to lint, because <c>YamlLinter.LintFilesAsync</c> (in
///     <c>DemaConsulting.YamlLint.Linting</c>) selects files itself; use it to list the files that would be linted
///     without linting them, or to test a path against ignore patterns. Start at <c>FileSelector.Select</c>.
/// </summary>
/// <remarks>
///     <para>
///         <b>Selecting.</b> <c>FileSelector.Select(FileSelectionRequest, CancellationToken)</c> returns a
///         <c>FileSelectionResult</c>: <c>Files</c>, the <c>SelectedFile</c> values in the order they are linted, and
///         <c>Failures</c>, the <c>FileFailure</c> values for paths that do not exist or cannot be read. A failure never
///         stops the selection. A <c>SelectedFile</c> has <c>FullPath</c> (the absolute path, for reading) and
///         <c>DisplayPath</c> (relative to the working directory, with <c>/</c> separators and no leading <c>./</c>;
///         this is the path that <c>LintProblem.FilePath</c> reports).
///     </para>
///     <para>
///         <b>The request.</b> <c>FileSelectionRequest</c> has <c>Paths</c> (the files and folders to look at; empty
///         means the working directory), <c>WorkingDirectory</c> (what relative paths and display paths are relative
///         to; the current directory when <see langword="null"/>), <c>Root</c> (what the patterns are relative to,
///         normally the directory of the configuration file; the working directory when <see langword="null"/>),
///         <c>YamlFiles</c> (required: the patterns that decide which files found in a folder are YAML files, normally
///         <c>YamlLintSettings.YamlFiles</c>), and <c>Ignore</c> (an <c>IgnorePatternSet</c>, normally
///         <c>YamlLintSettings.Ignore</c>).
///     </para>
///     <para>
///         <b>The rules of selection.</b> A path that names a <em>file</em> is selected whether or not it matches
///         <c>YamlFiles</c>, unless an ignore pattern excludes it. A path that names a <em>folder</em> is searched
///         recursively, including hidden folders such as <c>.github</c>. A folder that is named explicitly is searched even
///         when it is a symbolic link, but a symbolic link to a folder that is found during the search is not followed;
///         a file in it is selected when its path relative to <c>Root</c> matches <c>YamlFiles</c> and is not ignored.
///         A file outside <c>Root</c> is never ignored. The order is deterministic on every operating system: paths in
///         the order given, the files below a folder by their relative path with ordinal comparison, and a file
///         reached twice only once, at its first position.
///     </para>
///     <para>
///         <b>Ignore patterns.</b> <c>IgnorePatternSet.Parse</c> reads a block of text or a list of lines in the
///         gitignore syntax (the complete rules are in the remarks of the type) and <c>IsIgnored(relativePath,
///         isDirectory)</c> answers whether a path, relative to the root and with <c>/</c> separators, is ignored. The
///         last matching pattern decides, and a later <c>!</c> pattern can re-include a path even below an ignored
///         folder, as in yamllint. <c>IgnorePatternSet.Empty</c> ignores nothing.
///     </para>
///     <para>
///         <b>Key rules.</b> <c>Select</c> is synchronous, reads the file system (it reads no file contents and writes
///         nothing), and checks its <c>CancellationToken</c> between folders and files, throwing
///         <c>OperationCanceledException</c>. A null request throws <c>ArgumentNullException</c> from <c>Select</c>; a
///         null list or a null element throws it when it is assigned to the request. The request and the result copy
///         the lists that they are given and expose them read-only. All types are
///         immutable and everything is safe for concurrent use.
///     </para>
/// </remarks>
/// <example>
///     List the files that <c>yamllint --list-files src</c> would lint, with the default file patterns, then test a
///     path against ignore patterns.
///     <code language="csharp">
/// using System;
/// using System.IO;
/// using DemaConsulting.YamlLint.Configuration;
/// using DemaConsulting.YamlLint.FileSelection;
///
/// YamlLintSettings settings = YamlLintSettings.Default;
///
/// FileSelectionResult selection = FileSelector.Select(new FileSelectionRequest
/// {
///     Paths = ["src"],
///     WorkingDirectory = Directory.GetCurrentDirectory(),
///     YamlFiles = settings.YamlFiles,
///     Ignore = settings.Ignore ?? IgnorePatternSet.Empty,
/// });
///
/// foreach (SelectedFile file in selection.Files)
/// {
///     Console.WriteLine(file.DisplayPath);
/// }
///
/// foreach (FileFailure failure in selection.Failures)
/// {
///     Console.Error.WriteLine($"{failure.Path}: {failure.Message}");
/// }
///
/// // The gitignore syntax: ignore a folder, but keep one file of it
/// IgnorePatternSet ignore = IgnorePatternSet.Parse("/build/\n!/build/keep.yaml");
/// Console.WriteLine(ignore.IsIgnored("build/other.yaml"));
/// Console.WriteLine(ignore.IsIgnored("build/keep.yaml"));
/// </code>
/// </example>
internal static class NamespaceDoc
{
}
