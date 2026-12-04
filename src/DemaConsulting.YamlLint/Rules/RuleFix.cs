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

namespace DemaConsulting.YamlLint.Rules;

/// <summary>
///     A finding of a fixable rule together with the edits that remove it.
/// </summary>
/// <remarks>
///     The edits of one fix belong together: the engine applies all of them or none of them. A finding that
///     the rule cannot fix has no edits, and may have a <see cref="Reason"/> that tells the user why, so that the
///     fixing run can report the line instead of leaving it without a word. A fix of a safe rule may itself be
///     unsafe (<see cref="Safety"/>), when it is the only way to remove the finding but changes how a value is
///     written; the engine applies it only when unsafe fixes are enabled. Such a fix may carry a
///     <see cref="Fallback"/>, the edits of a safe fix of the same finding, which the engine applies when it refuses
///     the fix. The fix takes a snapshot of the edits it is created with, so that a later change of the collection
///     that the caller passed does not change the fix. A fix is an immutable value and is safe for concurrent use.
/// </remarks>
/// <param name="Finding">The finding that the fix removes; it is the same finding that <c>ILintRule.Check</c> reports.</param>
/// <param name="Edits">
///     The edits of the fix, against the text that was checked; empty when the finding cannot be fixed. Must
///     not be <see langword="null"/>; the fix keeps a read-only copy.
/// </param>
internal readonly record struct RuleFix(RuleFinding Finding, IReadOnlyList<TextEdit> Edits)
{
    /// <summary>
    ///     Gets the edits of the fix: an immutable snapshot of the edits that the fix was created with.
    /// </summary>
    /// <exception cref="ArgumentNullException">Thrown on creation when the edits are <see langword="null"/>.</exception>
    public IReadOnlyList<TextEdit> Edits { get; } = Snapshot(Edits);

    /// <summary>
    ///     Gets a value that tells whether the fix has edits.
    /// </summary>
    public bool IsFixable => Edits is { Count: > 0 };

    /// <summary>
    ///     Gets whether this fix is applied by default or only when unsafe fixes are enabled. The default is
    ///     <see cref="FixSafety.Safe"/>; a fix of an unsafe rule is unsafe whatever this value is.
    /// </summary>
    public FixSafety Safety { get; init; } = FixSafety.Safe;

    /// <summary>
    ///     Gets why the finding cannot be fixed, in words for a user, or <see langword="null"/> when the rule gives no
    ///     reason. Only a fix without edits has a reason.
    /// </summary>
    public string? Reason { get; init; }

    /// <summary>
    ///     Gets the edits of a safe fix of the same finding that the engine applies instead when it refuses this fix;
    ///     empty when there is none. The fix keeps an immutable snapshot of the edits it is given.
    /// </summary>
    /// <exception cref="ArgumentNullException">Thrown on initialization when the edits are <see langword="null"/>.</exception>
    public IReadOnlyList<TextEdit> Fallback
    {
        get => _fallback ?? [];
        init => _fallback = Snapshot(value);
    }

    /// <summary>
    ///     The snapshot of the fallback edits; <see langword="null"/> for a default value.
    /// </summary>
    private readonly IReadOnlyList<TextEdit>? _fallback;

    /// <summary>
    ///     Creates the result for a finding that cannot be fixed.
    /// </summary>
    /// <param name="finding">The finding.</param>
    /// <returns>A fix without edits.</returns>
    public static RuleFix Unfixable(RuleFinding finding) => new(finding, []);

    /// <summary>
    ///     Creates the result for a finding that cannot be fixed, with the reason to show to the user.
    /// </summary>
    /// <param name="finding">The finding.</param>
    /// <param name="reason">Why the finding cannot be fixed. Must not be <see langword="null"/>.</param>
    /// <returns>A fix without edits that carries the reason.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="reason"/> is <see langword="null"/>.</exception>
    public static RuleFix Unfixable(RuleFinding finding, string reason)
    {
        ArgumentNullException.ThrowIfNull(reason);
        return new RuleFix(finding, []) { Reason = reason };
    }

    /// <summary>
    ///     Creates the fix of a finding from its edits.
    /// </summary>
    /// <param name="finding">The finding.</param>
    /// <param name="edits">The edits; no edit means that the finding cannot be fixed.</param>
    /// <returns>The fix.</returns>
    public static RuleFix Of(RuleFinding finding, params TextEdit[] edits) => new(finding, edits);

    /// <summary>
    ///     Copies edits into a read-only collection that no caller holds a reference to.
    /// </summary>
    /// <param name="edits">The edits.</param>
    /// <returns>The snapshot.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="edits"/> is <see langword="null"/>.</exception>
    private static IReadOnlyList<TextEdit> Snapshot(IReadOnlyList<TextEdit> edits)
    {
        ArgumentNullException.ThrowIfNull(edits);
        return Array.AsReadOnly(edits.ToArray());
    }
}
