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

using DemaConsulting.YamlLint.Linting;

namespace DemaConsulting.YamlLint.Fixing;

/// <summary>
///     The outcome of fixing one file or text: the text before and after, the fixes that were applied or
///     refused, and the problems that are left.
/// </summary>
/// <remarks>
///     <para>
///         <see cref="FixedText"/> is the text after the last pass, without a byte order mark and with the line
///         endings that the original had (unless the <c>new-lines</c> rule changed them). A file that does not
///         parse, or that has nothing to fix, comes back unchanged: <see cref="IsChanged"/> is
///         <see langword="false"/> and <see cref="FixedText"/> equals <see cref="OriginalText"/>.
///         <see cref="RemainingProblems"/> are the problems of <see cref="FixedText"/>, found by a last check of
///         the fixed text, so they are exactly what a lint run of the fixed file reports.
///     </para>
///     <para>
///         The instance is immutable and safe for concurrent use; the lists are read-only copies.
///     </para>
/// </remarks>
public sealed class FixedFile
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="FixedFile"/> class.
    /// </summary>
    /// <param name="displayPath">The path as it is shown to users. Must not be <see langword="null"/>.</param>
    /// <param name="originalText">The text before fixing. Must not be <see langword="null"/>.</param>
    /// <param name="fixedText">The text after fixing. Must not be <see langword="null"/>.</param>
    /// <param name="passCount">The number of passes that changed the text; not negative.</param>
    /// <param name="reachedPassLimit">Whether the run stopped because it made the most passes that it was allowed.</param>
    /// <param name="appliedFixes">The fixes that were applied. Must not be <see langword="null"/>.</param>
    /// <param name="refusedFixes">The fixes that were refused. Must not be <see langword="null"/>.</param>
    /// <param name="remainingProblems">The problems of the fixed text. Must not be <see langword="null"/>.</param>
    /// <param name="wasWritten">Whether the fixed text was written to the file.</param>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>, or a list has a <see langword="null"/> element.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="passCount"/> is negative.</exception>
    public FixedFile(
        string displayPath,
        string originalText,
        string fixedText,
        int passCount,
        bool reachedPassLimit,
        IReadOnlyList<AppliedFix> appliedFixes,
        IReadOnlyList<RefusedFix> refusedFixes,
        IReadOnlyList<LintProblem> remainingProblems,
        bool wasWritten = false)
    {
        ArgumentNullException.ThrowIfNull(displayPath);
        ArgumentNullException.ThrowIfNull(originalText);
        ArgumentNullException.ThrowIfNull(fixedText);
        ArgumentOutOfRangeException.ThrowIfNegative(passCount);
        AppliedFixes = CopyOf(appliedFixes, nameof(appliedFixes));
        RefusedFixes = CopyOf(refusedFixes, nameof(refusedFixes));
        RemainingProblems = CopyOf(remainingProblems, nameof(remainingProblems));

        DisplayPath = displayPath;
        OriginalText = originalText;
        FixedText = fixedText;
        PassCount = passCount;
        ReachedPassLimit = reachedPassLimit;
        WasWritten = wasWritten;
    }

    /// <summary>
    ///     Gets the path of the file as it is shown to users: with <c>/</c> as separator for a file of
    ///     <see cref="YamlFixer.FixFilesAsync"/>, and exactly the display path that the caller gave to
    ///     <see cref="YamlFixer.FixText"/> otherwise.
    /// </summary>
    public string DisplayPath { get; }

    /// <summary>
    ///     Gets the text before fixing, without a byte order mark.
    /// </summary>
    public string OriginalText { get; }

    /// <summary>
    ///     Gets the text after fixing, without a byte order mark.
    /// </summary>
    public string FixedText { get; }

    /// <summary>
    ///     Gets a value that tells whether fixing changed the text.
    /// </summary>
    public bool IsChanged => !string.Equals(OriginalText, FixedText, StringComparison.Ordinal);

    /// <summary>
    ///     Gets a value that tells whether the fixed text was written to the file; always
    ///     <see langword="false"/> for a text, for a dry run, and for a file that did not change.
    /// </summary>
    public bool WasWritten { get; }

    /// <summary>
    ///     Gets the number of passes that changed the text.
    /// </summary>
    public int PassCount { get; }

    /// <summary>
    ///     Gets a value that tells whether the run stopped because it made the most passes that
    ///     <see cref="FixOptions.MaxPasses"/> allows while fixable problems were left.
    /// </summary>
    public bool ReachedPassLimit { get; }

    /// <summary>
    ///     Gets the fixes that were applied, in the order of the passes.
    /// </summary>
    public IReadOnlyList<AppliedFix> AppliedFixes { get; }

    /// <summary>
    ///     Gets the problems that the run did not fix, each with the reason: the fixes that the last pass refused
    ///     because they would have changed the loaded data (or, for a long line, added a problem or kept the line too
    ///     long), and the problems that their rule cannot fix and explains.
    /// </summary>
    public IReadOnlyList<RefusedFix> RefusedFixes { get; }

    /// <summary>
    ///     Gets the problems that a check of <see cref="FixedText"/> reports: the ones that have no fix, the
    ///     ones whose fix was refused, and, for a file that does not parse, the syntax problem.
    /// </summary>
    public IReadOnlyList<LintProblem> RemainingProblems { get; }

    /// <summary>
    ///     Creates the unified diff of the change.
    /// </summary>
    /// <returns>
    ///     The diff in the format of <c>diff -u</c> with the display path in the header and line feeds as line
    ///     breaks; the empty string when the text did not change.
    /// </returns>
    public string ToUnifiedDiff() => UnifiedDiff.Create(DisplayPath, OriginalText, FixedText);

    /// <summary>
    ///     Copies a list and rejects <see langword="null"/> elements.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="source">The list to copy.</param>
    /// <param name="name">The parameter name for exceptions.</param>
    /// <returns>A read-only wrapper of a private copy.</returns>
    private static IReadOnlyList<T> CopyOf<T>(IReadOnlyList<T> source, string name)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(source);
        var copy = source.ToArray();
        if (Array.IndexOf(copy, null) >= 0)
        {
            throw new ArgumentNullException(name, "An element must not be null.");
        }

        return Array.AsReadOnly(copy);
    }
}
