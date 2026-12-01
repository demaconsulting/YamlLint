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

namespace DemaConsulting.YamlLint.Linting;

/// <summary>
///     The outcome of linting: the problems that were found, the files that could not be checked, and the
///     counts that summarize them.
/// </summary>
/// <remarks>
///     <para>
///         <see cref="Problems"/> are ordered by the order in which the files were checked and, within a
///         file, by line, then column, then rule identifier (ordinal comparison), so the same input gives
///         the same output on every machine and in every run. A problem is never a failure: a
///         <see cref="FileFailure"/> says that a file could not be checked at all (it is missing, cannot be
///         read, or is not text in a supported encoding), whereas a problem says that a checked file does
///         not comply.
///     </para>
///     <para>
///         The result is immutable: the lists are copied when the result is created and are read-only, so
///         neither the creator nor a consumer can change them. It is safe for concurrent use.
///     </para>
/// </remarks>
public sealed class LintResult
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="LintResult"/> class.
    /// </summary>
    /// <param name="problems">The problems in report order. Must not be <see langword="null"/>; the list is copied.</param>
    /// <param name="failures">The files that could not be checked. Must not be <see langword="null"/>; the list is copied.</param>
    /// <param name="filesChecked">The number of files that were checked.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="problems"/>, <paramref name="failures"/>, or an element of them is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="filesChecked"/> is negative.</exception>
    public LintResult(IReadOnlyList<LintProblem> problems, IReadOnlyList<FileFailure> failures, int filesChecked)
    {
        ArgumentNullException.ThrowIfNull(problems);
        ArgumentNullException.ThrowIfNull(failures);
        ArgumentOutOfRangeException.ThrowIfNegative(filesChecked);

        // Copy the lists so that the caller cannot change the result later, and reject null elements here
        // rather than in a consumer that enumerates the result. The copies are read-only wrappers of private
        // arrays, so a consumer cannot change them by casting either.
        var problemArray = problems.ToArray();
        var failureArray = failures.ToArray();
        if (Array.IndexOf(problemArray, null) >= 0 || Array.IndexOf(failureArray, null) >= 0)
        {
            throw new ArgumentNullException(nameof(problems), "A problem or failure must not be null.");
        }

        Problems = Array.AsReadOnly(problemArray);
        Failures = Array.AsReadOnly(failureArray);
        FilesChecked = filesChecked;
        ErrorCount = problemArray.Count(problem => problem.Level == RuleLevel.Error);
        WarningCount = problemArray.Count(problem => problem.Level == RuleLevel.Warning);
    }

    /// <summary>
    ///     Gets the problems that were found, in report order: files in the order they were checked, then by
    ///     line, column, and rule identifier.
    /// </summary>
    public IReadOnlyList<LintProblem> Problems { get; }

    /// <summary>
    ///     Gets the files and paths that could not be checked, with the reason: selection failures first,
    ///     then files that could not be read or decoded, each in the order found.
    /// </summary>
    public IReadOnlyList<FileFailure> Failures { get; }

    /// <summary>
    ///     Gets the number of files that were read and checked, whether or not they have problems; a file
    ///     that could not be selected, read, or decoded is a failure and is not counted. For
    ///     <see cref="YamlLinter.LintText"/> the number is 1.
    /// </summary>
    public int FilesChecked { get; }

    /// <summary>
    ///     Gets the number of problems reported at <see cref="RuleLevel.Error"/>.
    /// </summary>
    public int ErrorCount { get; }

    /// <summary>
    ///     Gets the number of problems reported at <see cref="RuleLevel.Warning"/>.
    /// </summary>
    public int WarningCount { get; }
}
