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
///     the rule cannot fix has no edits. A fix is an immutable value and is safe for concurrent use.
/// </remarks>
/// <param name="Finding">The finding that the fix removes; it is the same finding that <c>ILintRule.Check</c> reports.</param>
/// <param name="Edits">The edits of the fix, against the text that was checked; empty when the finding cannot be fixed.</param>
internal readonly record struct RuleFix(RuleFinding Finding, IReadOnlyList<TextEdit> Edits)
{
    /// <summary>
    ///     Gets a value that tells whether the fix has edits.
    /// </summary>
    public bool IsFixable => Edits.Count > 0;

    /// <summary>
    ///     Creates the result for a finding that cannot be fixed.
    /// </summary>
    /// <param name="finding">The finding.</param>
    /// <returns>A fix without edits.</returns>
    public static RuleFix Unfixable(RuleFinding finding) => new(finding, []);

    /// <summary>
    ///     Creates the fix of a finding from its edits.
    /// </summary>
    /// <param name="finding">The finding.</param>
    /// <param name="edits">The edits; no edit means that the finding cannot be fixed.</param>
    /// <returns>The fix.</returns>
    public static RuleFix Of(RuleFinding finding, params TextEdit[] edits) => new(finding, edits);
}
