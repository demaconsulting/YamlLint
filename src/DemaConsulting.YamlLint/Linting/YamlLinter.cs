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
using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Linting;

/// <summary>
///     The entry point of the linter, and the type to start with: lints a text or a set of files with a set of settings.
/// </summary>
/// <remarks>
///     <para>
///         <see cref="LintText"/> lints one text that the caller already has. <see cref="LintFilesAsync"/>
///         selects the files (the paths of the request, the YAML file patterns and the ignore patterns of the
///         settings), reads and decodes each one, and lints it. Both create the enabled rules from the
///         settings first and throw an <see cref="ArgumentException"/> that lists every invalid option, so a
///         bad configuration is reported before anything is checked. A rule that is enabled but not yet
///         implemented is accepted and not checked. Get the settings from
///         <c>SettingsResolver.ResolveAsync</c>, which also gives the <c>SettingsRoot</c> that the request needs; the
///         example in <c>DemaConsulting.YamlLint.Linting</c> (the namespace documentation) shows the whole path
///         from configuration discovery to an exit code.
///     </para>
///     <para>
///         A file that is missing, cannot be read, or is not valid text does not stop the run: it is
///         reported as a failure in the result (a <c>FileFailure</c>, which lives in the
///         <c>DemaConsulting.YamlLint.FileSelection</c> namespace) and the other files are still linted. Files are
///         linted one after another in a deterministic order: the paths of the request in the order given, and
///         the files found below a folder in ordinal order of their path relative to that folder, each file once.
///     </para>
///     <para>
///         The methods are stateless and safe for concurrent use, also with the same settings: settings,
///         requests, and results are immutable and the rules hold no state. <see cref="LintText"/> is
///         synchronous, CPU bound, and cannot be canceled. <see cref="LintFilesAsync"/> checks its
///         cancellation token before each file and while it reads a file, and throws
///         <see cref="OperationCanceledException"/> (the instance may be a <see cref="TaskCanceledException"/>); a
///         token that is already canceled cancels the run before any file is checked. The file selection before
///         the first file is synchronous and also observes the token.
///     </para>
/// </remarks>
public static class YamlLinter
{
    /// <summary>
    ///     Lints a text.
    /// </summary>
    /// <param name="text">The YAML text. A leading byte order mark character is ignored. Must not be <see langword="null"/>.</param>
    /// <param name="displayPath">
    ///     The path to report in the problems and to match the ignore patterns of the rules against, for
    ///     example <c>config/app.yaml</c>; a name such as <c>&lt;text&gt;</c> is fine when the text has no file.
    ///     Backslashes are treated as separators for the ignore patterns. Must not be <see langword="null"/>.
    /// </param>
    /// <param name="settings">
    ///     The settings that select and configure the rules. The top-level ignore patterns and the file
    ///     patterns of the settings are not applied, because they select files. Must not be <see langword="null"/>.
    /// </param>
    /// <returns>The result; it has the one file checked, no failures, and the problems ordered by line, column, and rule.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when the options of an enabled rule are invalid; the message lists every problem.</exception>
    public static LintResult LintText(string text, string displayPath, YamlLintSettings settings)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(displayPath);
        ArgumentNullException.ThrowIfNull(settings);

        var rules = DocumentLinter.Configure(settings);
        var document = SourceDocument.Create(
            text.Length > 0 && text[0] == SourceReader.ByteOrderMarkCharacter ? text[1..] : text);
        var problems = DocumentLinter.Lint(document, displayPath, IgnorePathOfDisplayPath(displayPath), rules);
        return new LintResult(problems, [], 1);
    }

    /// <summary>
    ///     Selects the files to lint and lints them.
    /// </summary>
    /// <param name="request">The settings and the paths to lint. Must not be <see langword="null"/>.</param>
    /// <param name="cancellationToken">A token that cancels the run between files and while a file is read.</param>
    /// <returns>
    ///     A task that gives the result: the problems of all files in selection order, the paths that could
    ///     not be selected or read, and the number of files checked.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> or its settings are <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when the options of an enabled rule are invalid; the message lists every problem. It is thrown by the call, not by the returned task.</exception>
    /// <exception cref="OperationCanceledException">Thrown, by the returned task, when <paramref name="cancellationToken"/> is canceled, also when it was canceled before the call (the instance may be a <see cref="TaskCanceledException"/>).</exception>
    public static Task<LintResult> LintFilesAsync(LintFilesRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Settings);

        // Invalid settings are a caller error, so they are reported by the call itself
        var rules = DocumentLinter.Configure(request.Settings);
        return LintSelectedFilesAsync(request, rules, cancellationToken);
    }

    /// <summary>
    ///     Selects, reads, and lints the files of a request.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="rules">The configured rules.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result.</returns>
    private static async Task<LintResult> LintSelectedFilesAsync(
        LintFilesRequest request,
        IReadOnlyList<ConfiguredRule> rules,
        CancellationToken cancellationToken)
    {
        var workingDirectory = Path.GetFullPath(request.WorkingDirectory ?? Directory.GetCurrentDirectory());
        var root = Path.GetFullPath(request.SettingsRoot ?? workingDirectory, workingDirectory);
        var selection = FileSelector.Select(
            new FileSelectionRequest
            {
                Paths = request.Paths,
                WorkingDirectory = workingDirectory,
                Root = root,
                YamlFiles = request.Settings.YamlFiles,
                Ignore = request.Settings.Ignore ?? IgnorePatternSet.Empty
            },
            cancellationToken);

        var problems = new List<LintProblem>();
        var failures = new List<FileFailure>(selection.Failures);
        var checkedFiles = 0;
        foreach (var file in selection.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var text = await TryReadAsync(file, failures, cancellationToken).ConfigureAwait(false);
            if (text is null)
            {
                continue;
            }

            problems.AddRange(DocumentLinter.Lint(
                SourceDocument.Create(text),
                file.DisplayPath,
                IgnorePathOfFile(file.FullPath, root),
                rules));
            checkedFiles++;
        }

        return new LintResult(problems, failures, checkedFiles);
    }

    /// <summary>
    ///     Reads and decodes a file, recording a failure when that is not possible.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <param name="failures">The list that receives the failure.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The text of the file, or <see langword="null"/> when a failure was recorded.</returns>
    internal static async Task<string?> TryReadAsync(
        SelectedFile file,
        List<FileFailure> failures,
        CancellationToken cancellationToken)
    {
        var read = await TryReadBytesAsync(file, failures, cancellationToken).ConfigureAwait(false);
        return read?.Text;
    }

    /// <summary>
    ///     Reads and decodes a file, recording a failure when that is not possible, and keeps the bytes.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <param name="failures">The list that receives the failure.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The bytes and the text of the file, or <see langword="null"/> when a failure was recorded.</returns>
    internal static async Task<(byte[] Bytes, string Text)?> TryReadBytesAsync(
        SelectedFile file,
        List<FileFailure> failures,
        CancellationToken cancellationToken)
    {
        byte[] bytes;
        try
        {
            bytes = await File.ReadAllBytesAsync(file.FullPath, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            failures.Add(new FileFailure(file.DisplayPath, $"cannot read the file: {exception.Message}"));
            return null;
        }

        if (!SourceReader.TryDecode(bytes, out var text, out var error))
        {
            failures.Add(new FileFailure(file.DisplayPath, error));
            return null;
        }

        return (bytes, text);
    }

    /// <summary>
    ///     Gets the path that the ignore patterns of the rules are matched against for a file.
    /// </summary>
    /// <param name="fullPath">The full path of the file.</param>
    /// <param name="root">The full path of the root of the settings.</param>
    /// <returns>The path relative to the root with <c>/</c> as separator, or <see langword="null"/> when the file is outside the root.</returns>
    internal static string? IgnorePathOfFile(string fullPath, string root)
    {
        var relative = Path.GetRelativePath(root, fullPath);
        var outside = Path.IsPathRooted(relative)
            || relative == ".."
            || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            || relative.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal);
        return outside ? null : relative.Replace('\\', '/');
    }

    /// <summary>
    ///     Gets the path that the ignore patterns of the rules are matched against for a text.
    /// </summary>
    /// <param name="displayPath">The path the caller gave.</param>
    /// <returns>The path with <c>/</c> as separator and without a leading <c>./</c>, or <see langword="null"/> when it is absolute or leaves the root.</returns>
    internal static string? IgnorePathOfDisplayPath(string displayPath)
    {
        var path = displayPath.Replace('\\', '/');
        while (path.StartsWith("./", StringComparison.Ordinal))
        {
            path = path[2..];
        }

        var outside = path.Length == 0
            || Path.IsPathRooted(path)
            || path == ".."
            || path.StartsWith("../", StringComparison.Ordinal);
        return outside ? null : path;
    }
}
