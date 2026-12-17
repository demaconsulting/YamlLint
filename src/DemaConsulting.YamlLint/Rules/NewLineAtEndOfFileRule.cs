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
///     The <c>new-line-at-end-of-file</c> rule: a non-empty file must end with a line feed.
/// </summary>
/// <remarks>
///     The rule reports <c>no new line character at the end of file</c> once, at the last line, in the column
///     just after its last character. A file that is empty, or that ends with a line feed (or a carriage return
///     and line feed), complies. A last line that consists only of spaces is still a line without a terminator
///     and is reported. The rule has no options. It is stateless, so the one instance is immutable and safe for
///     concurrent use; it is synchronous and cannot be canceled. The fix appends the line terminator that the
///     file already uses. A block scalar that ends the file without a line break has no final line break in its
///     value, so appending one would change the value of a clipped or kept scalar (<c>|</c>, <c>&gt;</c>,
///     <c>|+</c>, <c>&gt;+</c>): that finding is refused with a reason and the scalar keeps its style. The rule is
///     therefore partly fixable.
/// </remarks>
internal sealed class NewLineAtEndOfFileRule : IFixableRule
{
    /// <summary>
    ///     The only instance of the rule, which has no state.
    /// </summary>
    private static readonly NewLineAtEndOfFileRule Instance = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="NewLineAtEndOfFileRule"/> class.
    /// </summary>
    private NewLineAtEndOfFileRule()
    {
    }

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts no options.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("new-line-at-end-of-file", options =>
    {
        var reader = new OptionReader(options);
        return RuleCreation.FromReader(reader, () => Instance);
    }, RuleFixability.Partial);

    /// <inheritdoc/>
    public string Id => "new-line-at-end-of-file";

    /// <inheritdoc/>
    public FixPhase Phase => FixPhase.Layout;

    /// <inheritdoc/>
    public DataRelaxation Relaxation => DataRelaxation.None;

    /// <inheritdoc/>
    public FixSafety Safety => FixSafety.Safe;

    /// <inheritdoc/>
    public IEnumerable<RuleFinding> Check(SourceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return AnalyzeLast(document, null).Select(fix => fix.Finding);
    }

    /// <inheritdoc/>
    public IEnumerable<RuleFix> Analyze(SourceDocument document, FixContext context)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(context);
        return AnalyzeLast(document, context);
    }

    /// <summary>
    ///     Checks the last line of the document.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <param name="context">The context that gives the terminator to append, or <see langword="null"/> when only the finding is needed.</param>
    /// <returns>The fix of the missing terminator, or nothing when the document complies.</returns>
    private static List<RuleFix> AnalyzeLast(SourceDocument document, FixContext? context)
    {
        // Only the last line can lack a terminator, and a last line without a terminator is never empty
        if (document.Lines.Count == 0)
        {
            return [];
        }

        var last = document.Lines[^1];
        if (last.Terminator.Length > 0)
        {
            return [];
        }

        var finding = new RuleFinding(last.Number, last.Length + 1, "no new line character at the end of file");
        var insert = TextEdit.Insert(document.Text.Length, context?.NewLine ?? "\n");
        if (context is null)
        {
            return [RuleFix.Of(finding, insert)];
        }
        // The end of a block scalar is not the end of its value: a final line break is part of it, so a scalar
        // that ends the file is kept as it is and the finding is refused when the break would change its value
        var fixer = new ScalarTextFixer(document);
        var scalar = fixer.ScalarAt(document.Text.Length - 1);
        return [scalar is null || fixer.KeepsValues([insert]) ? RuleFix.Of(finding, insert) : RuleFix.Unfixable(finding, ScalarTextFixer.ReasonFinalBreak)];
    }
}
