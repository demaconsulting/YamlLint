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
///     The <c>empty-lines</c> rule: a document must not contain too many consecutive blank lines.
/// </summary>
/// <remarks>
///     <para>
///         The options are <c>max</c> (the most blank lines allowed in a row inside the document; default 2),
///         <c>max-start</c> (the most allowed at the start of the document; default 0), and <c>max-end</c> (the
///         most allowed at its end; default 0). The start and end limits take precedence over <c>max</c>; for a
///         document of blank lines only, the end limit wins. A line is blank when it has no characters before its
///         terminator, so a line of spaces is not blank (the rule <c>trailing-spaces</c> covers it).
///     </para>
///     <para>
///         A run of blank lines is reported once, on its last blank line, in column 1, as
///         <c>too many blank lines (N &gt; M)</c>. The count and the special cases follow yamllint exactly, including
///         how it treats a run whose terminators are mixed. The document that consists of one line feed is
///         accepted. The rule instance is immutable and safe for concurrent use; it is synchronous and cannot be
///         canceled.
///     </para>
///     <para>
///         The fix deletes the surplus blank lines of the run. The blank lines of a block scalar or of a scalar that
///         spans lines can be part of its value: inside a block scalar, before its first line, at its end when
///         the <c>+</c> chomping indicator keeps them, and inside a multi-line plain or quoted scalar. Then the
///         lines are not deleted, the scalar keeps its style, and the finding is refused with a reason. The blank
///         lines at the end of a block scalar that is clipped or stripped, and all other blank lines, are deleted.
///         The rule is therefore partly fixable.
///     </para>
/// </remarks>
internal sealed class EmptyLinesRule : IFixableRule
{
    /// <summary>
    ///     The most blank lines allowed in a row inside the document.
    /// </summary>
    private readonly int _max;

    /// <summary>
    ///     The most blank lines allowed at the start of the document.
    /// </summary>
    private readonly int _maxStart;

    /// <summary>
    ///     The most blank lines allowed at the end of the document.
    /// </summary>
    private readonly int _maxEnd;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmptyLinesRule"/> class.
    /// </summary>
    /// <param name="max">The most blank lines allowed in a row inside the document.</param>
    /// <param name="maxStart">The most blank lines allowed at the start of the document.</param>
    /// <param name="maxEnd">The most blank lines allowed at the end of the document.</param>
    private EmptyLinesRule(int max, int maxStart, int maxEnd)
    {
        _max = max;
        _maxStart = maxStart;
        _maxEnd = maxEnd;
    }

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts the options
    ///     <c>max</c>, <c>max-start</c>, and <c>max-end</c>.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("empty-lines", options =>
    {
        var reader = new OptionReader(options, "max", "max-start", "max-end");
        var max = reader.ReadInteger("max", 2);
        var maxStart = reader.ReadInteger("max-start", 0);
        var maxEnd = reader.ReadInteger("max-end", 0);
        return RuleCreation.FromReader(reader, () => new EmptyLinesRule(max, maxStart, maxEnd));
    }, RuleFixability.Partial);

    /// <inheritdoc/>
    public string Id => "empty-lines";

    /// <summary>
    ///     Gets the most blank lines allowed in a row inside the document, so that a fix of another rule that writes
    ///     blank lines can stay within it.
    /// </summary>
    public int MaxBlankLines => _max;

    /// <inheritdoc/>
    public FixPhase Phase => FixPhase.Layout;

    /// <inheritdoc/>
    public DataRelaxation Relaxation => DataRelaxation.None;

    /// <inheritdoc/>
    public FixSafety Safety => FixSafety.Safe;

    /// <inheritdoc/>
    public IEnumerable<RuleFinding> Check(SourceDocument document)
    {
        // Validate eagerly: an iterator method would only throw when the sequence is first enumerated
        ArgumentNullException.ThrowIfNull(document);
        return AnalyzeLines(document, null).Select(fix => fix.Finding);
    }

    /// <inheritdoc/>
    public IEnumerable<RuleFix> Analyze(SourceDocument document, FixContext context)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(context);
        return AnalyzeLines(document, context);
    }

    /// <summary>
    ///     Finds the runs of blank lines that are too long and the edits that delete the surplus lines.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <param name="context">The context of the fix, or <see langword="null"/> when only the findings are needed.</param>
    /// <returns>One fix per run that is too long, in line order.</returns>
    private IEnumerable<RuleFix> AnalyzeLines(SourceDocument document, FixContext? context)
    {
        // The scalars that span lines are only looked at when a run is inside one
        var fixer = context is null ? null : new ScalarTextFixer(document);
        var text = document.Text;
        var offset = 0;
        foreach (var line in document.Lines)
        {
            // Only a blank line that ends with a terminator can end a run
            if (line.Text.Length == 0 && line.Terminator.Length > 0 && !ContinuesRun(text, offset + line.Terminator.Length))
            {
                var fix = CheckRunEnd(text, offset, line, fixer);
                if (fix is not null)
                {
                    yield return fix.Value;
                }
            }

            offset += line.Text.Length + line.Terminator.Length;
        }
    }

    /// <summary>
    ///     Determines whether the line after a blank line is a blank line too, whatever kind of terminator each
    ///     has, so that the run goes on and only its last line is reported.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="next">The offset of the line after the blank line in the text.</param>
    /// <returns><see langword="true"/> when the run continues; otherwise <see langword="false"/>.</returns>
    private static bool ContinuesRun(string text, int next) =>
        text.AsSpan(next).StartsWith("\n", StringComparison.Ordinal)
        || text.AsSpan(next).StartsWith("\r\n", StringComparison.Ordinal);

    /// <summary>
    ///     Counts the blank lines of the run that ends with the blank line at an offset and compares the count
    ///     with the limit that applies.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="offset">The offset of the last blank line of the run in the text.</param>
    /// <param name="last">The last blank line of the run.</param>
    /// <param name="fixer">Keeps the value of a scalar that spans lines, or <see langword="null"/> when only the finding is needed.</param>
    /// <returns>The fix, or <see langword="null"/> when the run is allowed.</returns>
    private RuleFix? CheckRunEnd(string text, int offset, SourceLine last, ScalarTextFixer? fixer)
    {
        // Count the terminators in front of the line: each belongs to one line of the run, and the first of them
        // ends the line before the run
        var start = offset;
        var blankLines = 0;
        // One whole terminator per step, so that line feeds and carriage return pairs can alternate
        while (start >= 1 && text[start - 1] == '\n')
        {
            blankLines++;
            start -= start >= 2 && text[start - 2] == '\r' ? 2 : 1;
        }

        var limit = _max;

        // A run at the start of the document has no terminator in front of its first line
        if (start == 0)
        {
            blankLines++;
            limit = _maxStart;
        }

        // A run that ends the document: the last line of a file is always supposed to end with a terminator
        if (EndsDocument(text, offset))
        {
            // The document of one line feed is allowed
            if (offset == 0)
            {
                return null;
            }

            limit = _maxEnd;
        }

        if (blankLines <= limit)
        {
            return null;
        }

        // The fix deletes the surplus terminators from the end of the run, which leaves the allowed number of
        // blank lines and keeps the terminator of the line in front of the run
        var finding = new RuleFinding(last.Number, 1, $"too many blank lines ({blankLines} > {limit})");
        var end = offset + last.Terminator.Length;
        var deleteFrom = end;
        for (var surplus = blankLines - limit; surplus > 0 && deleteFrom > 0; surplus--)
        {
            deleteFrom -= deleteFrom >= 2 && text[deleteFrom - 2] == '\r' && text[deleteFrom - 1] == '\n' ? 2 : 1;
        }

        // The blank lines of a scalar that spans lines can be part of its value; then the scalar is left as it
        // is, in the style it has, and the finding is refused with the reason
        var delete = TextEdit.Delete(deleteFrom, end);
        var scalar = fixer?.ScalarAt(deleteFrom);
        if (scalar is null || fixer!.KeepsValues([delete]))
        {
            return RuleFix.Of(finding, delete);
        }

        return RuleFix.Unfixable(finding, scalar.IsBlockScalar ? ScalarTextFixer.ReasonBlockBlankLines : ScalarTextFixer.ReasonScalarBlankLines);
    }

    /// <summary>
    ///     Determines whether the terminator of the blank line at an offset is the last thing in the text.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="offset">The offset of the blank line in the text.</param>
    /// <returns><see langword="true"/> when only the terminator follows the offset; otherwise <see langword="false"/>.</returns>
    private static bool EndsDocument(string text, int offset) =>
        (offset == text.Length - 1 && text[offset] == '\n')
        || (offset == text.Length - 2 && text[offset] == '\r' && text[offset + 1] == '\n');
}
