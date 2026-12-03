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

namespace DemaConsulting.YamlLint.Verify.Verification;

/// <summary>
///     What a finding of the verifier says.
/// </summary>
/// <remarks>
///     The first group are failures: an unsuppressed finding of one of these kinds makes the exit code 1. The
///     second group are informational: they are counted and listed but never fail a run.
/// </remarks>
internal enum FindingKind
{
    /// <summary>
    ///     lint-diff: the library reports a problem that yamllint does not.
    /// </summary>
    OursOnly,

    /// <summary>
    ///     lint-diff: yamllint reports a problem that the library does not (for a rule the library checks).
    /// </summary>
    TheirsOnly,

    /// <summary>
    ///     lint-diff: only one of the two calls the file invalid YAML.
    /// </summary>
    SyntaxMismatch,

    /// <summary>
    ///     lint-diff: the library threw an exception.
    /// </summary>
    OursCrash,

    /// <summary>
    ///     lint-diff: yamllint crashed, or could not be run.
    /// </summary>
    TheirsCrash,

    /// <summary>
    ///     Either side exceeded the time limit.
    /// </summary>
    Timeout,

    /// <summary>
    ///     The file cannot be read as UTF-8 text, so it cannot be verified.
    /// </summary>
    Unreadable,

    /// <summary>
    ///     fix-check: the fixer threw an exception.
    /// </summary>
    FixCrash,

    /// <summary>
    ///     fix-check: the fixer refused to fix a valid file.
    /// </summary>
    FixRefused,

    /// <summary>
    ///     fix-check: the fix changed the data in the YamlDotNet representation.
    /// </summary>
    DataChanged,

    /// <summary>
    ///     fix-check: the fix changed the data that PyYAML loads (or made the file impossible to load).
    /// </summary>
    PyYamlDataChanged,

    /// <summary>
    ///     fix-check: the fix changed the text of the comments (modulo white space).
    /// </summary>
    CommentsChanged,

    /// <summary>
    ///     fix-check: a second fix changed the result again.
    /// </summary>
    NotIdempotent,

    /// <summary>
    ///     fix-check: the fixed text still has lint problems.
    /// </summary>
    NotLintClean,

    /// <summary>
    ///     Informational: both report the problem but with different messages.
    /// </summary>
    MessageDiffers,

    /// <summary>
    ///     Informational: both call the file invalid but at different places.
    /// </summary>
    SyntaxPositionDiffers,

    /// <summary>
    ///     Informational: a difference in a file that both call invalid YAML.
    /// </summary>
    SyntaxFileDifference,

    /// <summary>
    ///     Informational: PyYAML cannot load the original file, so the PyYAML data check was skipped.
    /// </summary>
    PyYamlSkipped,

    /// <summary>
    ///     Informational (fix-check): a problem remains because its rule is not fixed by design: the rule is
    ///     report-only (<c>key-duplicates</c>), or its fix is unsafe and the unsafe fixes are off.
    /// </summary>
    NotFixedByDesign
}

/// <summary>
///     Helpers for <see cref="FindingKind"/>.
/// </summary>
internal static class FindingKinds
{
    /// <summary>
    ///     Determines whether a kind is a failure.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns><see langword="true"/> for the failure kinds, <see langword="false"/> for the informational kinds.</returns>
    public static bool IsFailure(this FindingKind kind) => kind < FindingKind.MessageDiffers;

    /// <summary>
    ///     Gets the name of a kind as it appears in reports and suppression files.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The lower-case, hyphenated name, for example <c>ours-only</c>.</returns>
    public static string Name(this FindingKind kind) => kind switch
    {
        FindingKind.OursOnly => "ours-only",
        FindingKind.TheirsOnly => "theirs-only",
        FindingKind.SyntaxMismatch => "syntax-mismatch",
        FindingKind.OursCrash => "ours-crash",
        FindingKind.TheirsCrash => "theirs-crash",
        FindingKind.Timeout => "timeout",
        FindingKind.Unreadable => "unreadable",
        FindingKind.FixCrash => "fix-crash",
        FindingKind.FixRefused => "fix-refused",
        FindingKind.DataChanged => "data-changed",
        FindingKind.PyYamlDataChanged => "pyyaml-data-changed",
        FindingKind.CommentsChanged => "comments-changed",
        FindingKind.NotIdempotent => "not-idempotent",
        FindingKind.NotLintClean => "not-lint-clean",
        FindingKind.MessageDiffers => "message-differs",
        FindingKind.SyntaxPositionDiffers => "syntax-position-differs",
        FindingKind.SyntaxFileDifference => "syntax-file-difference",
        FindingKind.NotFixedByDesign => "not-fixed-by-design",
        _ => "pyyaml-skipped"
    };

    /// <summary>
    ///     Finds a kind by its name.
    /// </summary>
    /// <param name="name">The name as written by <see cref="Name"/>.</param>
    /// <param name="kind">Receives the kind.</param>
    /// <returns><see langword="true"/> when the name is a kind.</returns>
    public static bool TryParse(string name, out FindingKind kind)
    {
        var matches = Enum.GetValues<FindingKind>().Where(candidate => string.Equals(candidate.Name(), name, StringComparison.Ordinal)).ToList();
        kind = matches.Count > 0 ? matches[0] : default;
        return matches.Count > 0;
    }
}

/// <summary>
///     One difference or problem that the verifier found.
/// </summary>
/// <param name="Path">The full path of the file.</param>
/// <param name="Config">The name of the configuration the file was verified with.</param>
/// <param name="Kind">What the finding says.</param>
/// <param name="Rule">The rule it concerns, or the empty string.</param>
/// <param name="Line">The 1-based line, or 0 when the finding has no position.</param>
/// <param name="Column">The 1-based column, or 0 when the finding has no position.</param>
/// <param name="Detail">The evidence: the messages, the exception or the differing data.</param>
/// <param name="SuppressionReason">The reason of the suppression that covers the finding, or <see langword="null"/>.</param>
internal sealed record Finding(
    string Path,
    string Config,
    FindingKind Kind,
    string Rule,
    int Line,
    int Column,
    string Detail,
    string? SuppressionReason = null)
{
    /// <summary>
    ///     Gets a value indicating whether the finding fails the run: a failure kind that no suppression covers.
    /// </summary>
    public bool IsUnexpected => Kind.IsFailure() && SuppressionReason is null;

    /// <summary>
    ///     Gets a value indicating whether a suppression covers the finding.
    /// </summary>
    public bool IsSuppressed => Kind.IsFailure() && SuppressionReason is not null;
}
