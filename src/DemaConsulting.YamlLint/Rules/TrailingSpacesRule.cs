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
///     The fix deletes the run of whitespace that ends the line. The lines of block scalar content have no fix,
///     because their trailing spaces are part of the loaded data.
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
    public IEnumerable<RuleFinding> Check(SourceDocument document)
    {
        // Validate eagerly: an iterator method would only throw when the sequence is first enumerated
        ArgumentNullException.ThrowIfNull(document);
        return AnalyzeLines(document).Select(fix => fix.Finding);
    }

    /// <inheritdoc/>
    public IEnumerable<RuleFix> Analyze(SourceDocument document, FixContext context)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(context);
        return AnalyzeLines(document);
    }

    /// <summary>
    ///     Finds the lines that end with spaces or tabs and the edits that remove the spaces.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <returns>One fix per line with trailing spaces, in line order.</returns>
    private static IEnumerable<RuleFix> AnalyzeLines(SourceDocument document)
    {
        // The block scalar lines are only looked up when a finding needs them
        HashSet<int>? blockLines = null;
        foreach (var line in document.Lines)
        {
            // Walk back over the whitespace that ends the line; the run only counts as trailing spaces when it
            // starts with a space or a tab (a lone form feed, for example, does not)
            var text = line.Text;
            var start = text.Length;
            while (start > 0 && Whitespace.Contains(text[start - 1]))
            {
                start--;
            }

            if (start != text.Length && text[start] is ' ' or '\t')
            {
                var finding = new RuleFinding(line.Number, line.ColumnOf(start), "trailing spaces");
                blockLines ??= BlockScalarContent.Lines(document);

                // The trailing spaces of block scalar content are data, so nothing is deleted there
                yield return blockLines.Contains(line.Number)
                    ? RuleFix.Unfixable(finding)
                    : RuleFix.Of(finding, TextEdit.Delete(line.StartIndex + start, line.StartIndex + text.Length));
            }
        }
    }
}
