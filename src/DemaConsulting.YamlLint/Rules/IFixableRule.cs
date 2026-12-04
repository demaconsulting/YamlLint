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
///     The contract of a rule that can fix the problems it reports: the rule opts in by implementing it.
/// </summary>
/// <remarks>
///     <para>
///         A fixable rule has one analysis, <see cref="Analyze"/>, that yields every finding together with
///         the edits that remove it; <see cref="ILintRule.Check"/> of the rule returns just the findings of
///         that analysis, so the report and the fix can never disagree about what is wrong. A finding that
///         the rule cannot fix is yielded without edits, optionally with a reason for the user. A single fix may be
///         marked as unsafe by a safe rule. To make a rule fixable: implement this interface,
///         build the edits where the finding is built, and give the rule's descriptor a fixability.
///     </para>
///     <para>
///         A fix must keep the loaded data of the document; the fixing engine checks that after every pass and
///         refuses a pass that changes data, under YAML 1.1 and under YAML 1.2, except for the differences that
///         <see cref="Relaxation"/> allows an unsafe rule. A fix of the <see cref="FixPhase.Wrapping"/> phase must
///         also add no problem of any enabled rule and remove its own problem, because nothing runs after that phase.
///         Implementations are immutable and safe for concurrent use, perform no I/O, and cannot be canceled.
///     </para>
/// </remarks>
internal interface IFixableRule : ILintRule
{
    /// <summary>
    ///     Gets the stage of a fixing pass in which the fixes of this rule are applied.
    /// </summary>
    FixPhase Phase { get; }

    /// <summary>
    ///     Gets the differences in the loaded data that the fixes of this rule may cause on purpose.
    /// </summary>
    DataRelaxation Relaxation { get; }

    /// <summary>
    ///     Gets whether the fixes of this rule are applied by default (<see cref="FixSafety.Safe"/>) or only when
    ///     unsafe fixes are enabled (<see cref="FixSafety.Unsafe"/>). A safe rule declares no
    ///     <see cref="Relaxation"/>; the value must match the one of the descriptor of the rule.
    /// </summary>
    FixSafety Safety { get; }

    /// <summary>
    ///     Analyzes a document and yields every finding with the edits that fix it.
    /// </summary>
    /// <param name="document">The document to analyze. Must not be <see langword="null"/>.</param>
    /// <param name="context">What the fixes need to know besides the text. Must not be <see langword="null"/>.</param>
    /// <returns>
    ///     The fixes in document order (by line, then column), one for each finding that
    ///     <see cref="ILintRule.Check"/> reports, with no edits for a finding that cannot be fixed. The sequence
    ///     may be lazily evaluated, so callers enumerate it once.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    IEnumerable<RuleFix> Analyze(SourceDocument document, FixContext context);
}
