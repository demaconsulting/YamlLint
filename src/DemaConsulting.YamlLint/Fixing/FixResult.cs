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
///     The outcome of fixing a set of files: what happened to each file, the problems that are left, and the
///     files that could not be read or written.
/// </summary>
/// <remarks>
///     The counts are computed from the files when the result is created. The result is immutable and safe for
///     concurrent use; the lists are read-only copies.
/// </remarks>
public sealed class FixResult
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="FixResult"/> class.
    /// </summary>
    /// <param name="files">The fixed files in processing order. Must not be <see langword="null"/>.</param>
    /// <param name="failures">The paths that could not be selected, read, or written. Must not be <see langword="null"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>, or a list has a <see langword="null"/> element.</exception>
    public FixResult(IReadOnlyList<FixedFile> files, IReadOnlyList<FileFailure> failures)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(failures);

        // Copy the lists so that the caller cannot change the result later
        var fileArray = files.ToArray();
        var failureArray = failures.ToArray();
        if (Array.IndexOf(fileArray, null) >= 0 || Array.IndexOf(failureArray, null) >= 0)
        {
            throw new ArgumentNullException(nameof(files), "A file or failure must not be null.");
        }

        Files = Array.AsReadOnly(fileArray);
        Failures = Array.AsReadOnly(failureArray);
        RemainingProblems = Array.AsReadOnly(fileArray.SelectMany(file => file.RemainingProblems).ToArray());
        ErrorCount = RemainingProblems.Count(problem => problem.Level == RuleLevel.Error);
        WarningCount = RemainingProblems.Count(problem => problem.Level == RuleLevel.Warning);
        FilesChanged = fileArray.Count(file => file.IsChanged);
        AppliedCount = fileArray.Sum(file => file.AppliedFixes.Count);
    }

    /// <summary>
    ///     Gets the files that were checked, in processing order, each with its outcome.
    /// </summary>
    public IReadOnlyList<FixedFile> Files { get; }

    /// <summary>
    ///     Gets the paths that could not be selected, read, or written, with the reason.
    /// </summary>
    public IReadOnlyList<FileFailure> Failures { get; }

    /// <summary>
    ///     Gets the number of files that were checked.
    /// </summary>
    public int FilesChecked => Files.Count;

    /// <summary>
    ///     Gets the number of files whose text fixing changed, which for a dry run is the number that would be written.
    /// </summary>
    public int FilesChanged { get; }

    /// <summary>
    ///     Gets the number of fixes that were applied, in all files.
    /// </summary>
    public int AppliedCount { get; }

    /// <summary>
    ///     Gets the problems that are left in the fixed files, in processing order.
    /// </summary>
    public IReadOnlyList<LintProblem> RemainingProblems { get; }

    /// <summary>
    ///     Gets the number of remaining problems at <see cref="RuleLevel.Error"/>.
    /// </summary>
    public int ErrorCount { get; }

    /// <summary>
    ///     Gets the number of remaining problems at <see cref="RuleLevel.Warning"/>.
    /// </summary>
    public int WarningCount { get; }
}
