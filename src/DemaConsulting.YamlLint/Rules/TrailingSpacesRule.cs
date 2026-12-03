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
///     The <c>trailing-spaces</c> rule: a line must not end with spaces or tabs.
/// </summary>
/// <remarks>
///     The rule reports <c>trailing spaces</c> at the column of the first space or tab of the run of whitespace
///     that ends the line. A line that consists only of spaces and tabs is reported at column 1. As in yamllint,
///     the run of whitespace that ends the line is found first (spaces, tabs, form feeds, vertical tabs, and
///     carriage returns all belong to it) and is reported only when its first character is a space or a tab:
///     a run that begins with a form feed or a vertical tab, such as a form feed followed by spaces, is not
///     reported. The carriage return of a carriage return and line feed terminator is not part of the line
///     and is never reported. The rule has no options. It is stateless, so the one instance is immutable and
///     safe for concurrent use; it is synchronous and cannot be canceled.
///     The fix deletes the run of whitespace that ends the line. On a line of block scalar content the whitespace
///     is part of the loaded data, so the fix deletes it only where that provably leaves the value as it is: on
///     the header line of the scalar and on an empty line of the scalar (a line of spaces that is not longer than
///     the indentation of the scalar). The whitespace of a line of text is never deleted and the block scalar is
///     never written as a quoted scalar: the finding stays, without a fix, and the scalar is left as it is. The
///     rule is therefore partly fixable.
/// </remarks>
internal sealed class TrailingSpacesRule : IFixableRule
{
    /// <summary>
    ///     The characters that Python's <c>string.whitespace</c> contains, which yamllint treats as whitespace
    ///     when it looks for the start of the trailing run.
    /// </summary>
    private const string Whitespace = " \t\n\r\u000b\u000c";

    /// <summary>
    ///     The only instance of the rule, which has no state.
    /// </summary>
    private static readonly TrailingSpacesRule Instance = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="TrailingSpacesRule"/> class.
    /// </summary>
    private TrailingSpacesRule()
    {
    }

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts no options.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("trailing-spaces", options =>
    {
        var reader = new OptionReader(options);
        return RuleCreation.FromReader(reader, () => Instance);
    }, RuleFixability.Partial);

    /// <inheritdoc/>
    public string Id => "trailing-spaces";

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
    ///     Finds the lines that end with spaces or tabs and the edits that remove the spaces.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <param name="context">The context of the fix, or <see langword="null"/> when only the findings are needed.</param>
    /// <returns>One fix per line with trailing spaces, in line order.</returns>
    private static IEnumerable<RuleFix> AnalyzeLines(SourceDocument document, FixContext? context)
    {
        // The scalars that span lines are only looked at when a finding is inside one
        ScalarTextFixer? fixer = null;
        var rewrites = new Dictionary<int, IReadOnlyList<TextEdit>?>();
        var blockDeletes = new Dictionary<int, HashSet<int>>();
        foreach (var line in document.Lines)
        {
            var start = TrailingStart(line.Text);
            if (start < 0)
            {
                continue;
            }

            var finding = new RuleFinding(line.Number, line.ColumnOf(start), "trailing spaces");
            var delete = TextEdit.Delete(line.StartIndex + start, line.StartIndex + line.Text.Length);
            var scalar = context is null ? null : (fixer ??= new ScalarTextFixer(document, context)).ScalarAt(delete.Start);
            if (scalar is null)
            {
                yield return RuleFix.Of(finding, delete);
                continue;
            }

            // The whitespace of a block scalar can be part of its value. It is deleted only where that provably
            // keeps the value; elsewhere the block scalar is left as it is and the finding has no fix
            if (scalar.IsBlockScalar)
            {
                if (!blockDeletes.TryGetValue(scalar.Start.Index, out var safe))
                {
                    safe = SafeBlockDeletes(document, scalar, fixer!);
                    blockDeletes[scalar.Start.Index] = safe;
                }

                yield return safe.Contains(delete.Start) ? RuleFix.Of(finding, delete) : RuleFix.Unfixable(finding);
                continue;
            }

            // Inside another scalar that spans lines the spaces can be part of its value: either all of them can
            // go without changing the value, or the scalar is written another way
            if (!rewrites.TryGetValue(scalar.Start.Index, out var rewrite))
            {
                var deletes = TrailingDeletes(document, scalar);
                var fixedEdits = fixer!.Fix(scalar, deletes);
                rewrite = ReferenceEquals(fixedEdits, deletes) ? null : fixedEdits;
                rewrites[scalar.Start.Index] = rewrite;
            }

            yield return rewrite is null ? RuleFix.Of(finding, delete) : new RuleFix(finding, rewrite);
        }
    }

    /// <summary>
    ///     Finds where the run of whitespace that ends a line starts, when the rule reports it.
    /// </summary>
    /// <param name="text">The text of the line.</param>
    /// <returns>The index of the first character of the run; -1 when the line has no trailing spaces to report.</returns>
    private static int TrailingStart(string text)
    {
        // Walk back over the whitespace that ends the line; the run only counts as trailing spaces when it
        // starts with a space or a tab (a lone form feed, for example, does not)
        var start = text.Length;
        while (start > 0 && Whitespace.Contains(text[start - 1]))
        {
            start--;
        }

        return start != text.Length && text[start] is ' ' or '\t' ? start : -1;
    }

    /// <summary>
    ///     Finds the trailing whitespace of a block scalar that can be deleted without changing any value.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="scalar">The block scalar token.</param>
    /// <param name="fixer">Tells whether edits keep the values of the scalars of the document.</param>
    /// <returns>The offsets where the deletable runs of whitespace start.</returns>
    private static HashSet<int> SafeBlockDeletes(SourceDocument document, SourceToken scalar, ScalarTextFixer fixer)
    {
        // Only the header line and a line that holds nothing but whitespace can be deleted; the whitespace of a
        // line of text is part of the value. The value check decides whether the deletion really is safe: a
        // line of spaces that is longer than the indentation of the scalar is content, for example
        var candidates = new List<TextEdit>();
        for (var number = scalar.Start.Line; number <= scalar.End.Line && number <= document.Lines.Count; number++)
        {
            var line = document.Lines[number - 1];
            var start = TrailingStart(line.Text);
            if (start >= 0
                && (number == scalar.Start.Line || start == 0)
                && line.StartIndex + start > scalar.Start.Index
                && line.StartIndex + start < scalar.End.Index)
            {
                candidates.Add(TextEdit.Delete(line.StartIndex + start, line.StartIndex + line.Text.Length));
            }
        }

        // The deletions are normally all safe, which one check shows; otherwise each is checked on its own
        if (candidates.Count > 0 && !fixer.KeepsValues(candidates))
        {
            candidates = [.. candidates.Where(candidate => fixer.KeepsValues([candidate]))];
            if (candidates.Count > 0 && !fixer.KeepsValues(candidates))
            {
                candidates.Clear();
            }
        }

        return [.. candidates.Select(candidate => candidate.Start)];
    }

    /// <summary>
    ///     Gets the edits that delete the trailing spaces of every line that is inside a scalar.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="scalar">The scalar token.</param>
    /// <returns>One deletion for each line of the scalar that has trailing spaces inside the scalar.</returns>
    private static List<TextEdit> TrailingDeletes(SourceDocument document, SourceToken scalar)
    {
        var deletes = new List<TextEdit>();
        for (var number = scalar.Start.Line; number <= scalar.End.Line && number <= document.Lines.Count; number++)
        {
            var line = document.Lines[number - 1];
            var start = TrailingStart(line.Text);
            if (start >= 0 && line.StartIndex + start > scalar.Start.Index && line.StartIndex + start < scalar.End.Index)
            {
                deletes.Add(TextEdit.Delete(line.StartIndex + start, line.StartIndex + line.Text.Length));
            }
        }

        return deletes;
    }
}
