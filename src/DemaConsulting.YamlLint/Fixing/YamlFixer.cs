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
using DemaConsulting.YamlLint.Linting;

namespace DemaConsulting.YamlLint.Fixing;

/// <summary>
///     The entry point of the fixer: fixes a text or a set of files with a set of settings, without changing
///     what the YAML loads to.
/// </summary>
/// <remarks>
///     <para>
///         <see cref="FixText"/> fixes one text that the caller already has. <see cref="FixFilesAsync"/> selects
///         the files like <see cref="YamlLinter.LintFilesAsync"/> does, reads each one, fixes it, and writes it back
///         when the text changed. Both use the rules that the settings enable, their options, the
///         <c># yamllint</c> directives, and the ignore patterns of the rules, so a problem that the linter does
///         not report is not fixed, and a rule that is disabled at a line does not change that line.
///     </para>
///     <para>
///         Fixing is a loop: check the text, apply the fixes of the problems that have one, check again, and
///         repeat until no fixable problem is left, a pass makes no progress, or
///         <see cref="FixOptions.MaxPasses"/> is reached. After every pass the data that the text loads to is
///         compared with the data before, under YAML 1.1 rules like yamllint's loader, and a pass that would
///         change it is not applied: its fixes are refused and listed. A file that does not parse is never
///         changed and reports its syntax problem. A file keeps its encoding, its byte order mark, and its line
///         ending style, and is written only when its text changed, through a temporary file in the same
///         folder that replaces the original and keeps its metadata (attributes and access control list on
///         Windows, permission mode elsewhere), so a failed write does not leave a half-written file.
///     </para>
///     <para>
///         A file that is missing, cannot be read or written, or is not valid text does not stop the run: it is
///         reported as a failure in the result and the other files are still fixed. The methods are stateless
///         and safe for concurrent use for different files; two runs that fix the same file at the same time
///         race like any two writers. <see cref="FixText"/> is synchronous, CPU bound, and cannot be canceled.
///         <see cref="FixFilesAsync"/> checks its cancellation token before each file, while it reads a file, and
///         between the passes on a file, and throws <see cref="OperationCanceledException"/>; files that were
///         written before the cancellation stay fixed.
///     </para>
/// </remarks>
public static class YamlFixer
{
    /// <summary>
    ///     Fixes a text.
    /// </summary>
    /// <param name="text">The YAML text. A leading byte order mark character is ignored. Must not be <see langword="null"/>.</param>
    /// <param name="displayPath">
    ///     The path to report in the problems and to match the ignore patterns of the rules against, as for
    ///     <see cref="YamlLinter.LintText"/>. Must not be <see langword="null"/>.
    /// </param>
    /// <param name="settings">The settings that select and configure the rules. Must not be <see langword="null"/>.</param>
    /// <param name="options">The options of the run; <see langword="null"/> means <see cref="FixOptions.Default"/>.</param>
    /// <returns>The outcome: the fixed text, the fixes that were applied and refused, and the problems that remain.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/>, <paramref name="displayPath"/>, or <paramref name="settings"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when the options of an enabled rule are invalid; the message lists every problem.</exception>
    public static FixedFile FixText(string text, string displayPath, YamlLintSettings settings, FixOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(displayPath);
        ArgumentNullException.ThrowIfNull(settings);

        var rules = DocumentLinter.Configure(settings);
        var original = text.Length > 0 && text[0] == SourceReader.ByteOrderMarkCharacter ? text[1..] : text;
        var outcome = DocumentFixer.Fix(
            displayPath,
            original,
            YamlLinter.IgnorePathOfDisplayPath(displayPath),
            rules,
            options ?? FixOptions.Default,
            CancellationToken.None);
        return ToFixedFile(displayPath, original, outcome, wasWritten: false);
    }

    /// <summary>
    ///     Selects the files, fixes them, and writes the files that changed.
    /// </summary>
    /// <param name="request">The settings, the paths, and the options. Must not be <see langword="null"/>.</param>
    /// <param name="cancellationToken">A token that cancels the run between files, while a file is read, and between passes.</param>
    /// <returns>
    ///     A task that gives the result: what happened to each file that was checked, the problems that are
    ///     left, and the paths that could not be selected, read, or written.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> or its settings are <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when the options of an enabled rule are invalid; the message lists every problem. It is thrown by the call, not by the returned task.</exception>
    /// <exception cref="OperationCanceledException">Thrown, by the returned task, when <paramref name="cancellationToken"/> is canceled, also when it was canceled before the call (the instance may be a <see cref="TaskCanceledException"/>).</exception>
    public static Task<FixResult> FixFilesAsync(FixFilesRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Settings);

        // Invalid settings are a caller error, so they are reported by the call itself
        var rules = DocumentLinter.Configure(request.Settings);
        return FixSelectedFilesAsync(request, rules, cancellationToken);
    }

    /// <summary>
    ///     Selects, reads, fixes, and writes the files of a request.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="rules">The configured rules.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result.</returns>
    private static async Task<FixResult> FixSelectedFilesAsync(
        FixFilesRequest request,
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

        var files = new List<FixedFile>();
        var failures = new List<FileFailure>(selection.Failures);
        foreach (var file in selection.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var read = await YamlLinter.TryReadBytesAsync(file, failures, cancellationToken).ConfigureAwait(false);
            if (read is null)
            {
                continue;
            }

            var (bytes, text) = read.Value;
            var outcome = DocumentFixer.Fix(
                file.DisplayPath,
                text,
                YamlLinter.IgnorePathOfFile(file.FullPath, root),
                rules,
                request.Options,
                cancellationToken);

            // A file is written only when its text changed, and a dry run writes nothing; a text that cannot be
            // encoded in the encoding of the file is a failure of that file, and the file is left untouched
            var written = false;
            if (request.WriteChanges && !string.Equals(outcome.Text, text, StringComparison.Ordinal))
            {
                if (SourceReader.TryEncode(outcome.Text, bytes, out var encoded, out var encodeError))
                {
                    written = TryWrite(file, encoded, failures);
                }
                else
                {
                    failures.Add(new FileFailure(file.DisplayPath, $"cannot write the file: {encodeError}"));
                }
            }

            files.Add(ToFixedFile(file.DisplayPath, text, outcome, written));
        }

        return new FixResult(files, failures);
    }

    /// <summary>
    ///     Turns the outcome of the loop into the public result of a file.
    /// </summary>
    /// <param name="displayPath">The path to show.</param>
    /// <param name="original">The text before fixing.</param>
    /// <param name="outcome">The outcome of the loop.</param>
    /// <param name="wasWritten">Whether the fixed text was written.</param>
    /// <returns>The fixed file.</returns>
    private static FixedFile ToFixedFile(string displayPath, string original, FixOutcome outcome, bool wasWritten) =>
        new(
            displayPath,
            original,
            outcome.Text,
            outcome.Passes,
            outcome.ReachedPassLimit,
            outcome.Applied,
            outcome.Refused,
            outcome.Remaining,
            wasWritten);

    /// <summary>
    ///     Writes a file through a temporary file in the same folder, so that the original is replaced in one step
    ///     and keeps its metadata: on Windows the replacement takes the attributes and the access control list of
    ///     the original, on other systems it gets the permission mode of the original. The owner of the file is
    ///     not preserved.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <param name="bytes">The new content.</param>
    /// <param name="failures">The list that receives the failure.</param>
    /// <returns><see langword="true"/> when the file was replaced; <see langword="false"/> when a failure was recorded.</returns>
    private static bool TryWrite(SelectedFile file, byte[] bytes, List<FileFailure> failures)
    {
        var directory = Path.GetDirectoryName(file.FullPath) ?? ".";
        var temporary = Path.Combine(directory, $".{Path.GetFileName(file.FullPath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllBytes(temporary, bytes);

            // The replacement keeps the permissions of the original on systems that have them
            if (OperatingSystem.IsWindows())
            {
                // The replace operation carries the attributes and the access control list of the original over to
                // the new file; a file system that cannot store them has nothing to carry
                File.Replace(temporary, file.FullPath, null, ignoreMetadataErrors: true);
            }
            else
            {
                File.SetUnixFileMode(temporary, File.GetUnixFileMode(file.FullPath));
                File.Move(temporary, file.FullPath, overwrite: true);
            }

            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            failures.Add(new FileFailure(file.DisplayPath, $"cannot write the file: {exception.Message}"));
            DeleteQuietly(temporary);
            return false;
        }
    }

    /// <summary>
    ///     Deletes a temporary file after a failed write; a file that cannot be deleted is left behind.
    /// </summary>
    /// <param name="path">The path of the temporary file.</param>
    private static void DeleteQuietly(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Nothing more can be done: the failure of the write has already been recorded
        }
    }
}
