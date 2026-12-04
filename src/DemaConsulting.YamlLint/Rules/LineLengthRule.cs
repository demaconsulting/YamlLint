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
///     The <c>line-length</c> rule: a line must not be longer than a limit, with exceptions for words that cannot
///     be broken.
/// </summary>
/// <remarks>
///     <para>
///         The options are <c>max</c> (the longest accepted line in characters, inclusive; default 80),
///         <c>allow-non-breakable-words</c> (default <see langword="true"/>), and
///         <c>allow-non-breakable-inline-mappings</c> (default <see langword="false"/>, and when set it implies
///         <c>allow-non-breakable-words</c>). The length is counted in Unicode code points, without the line
///         terminator. A line that is too long is reported as <c>line too long (N &gt; M characters)</c> at column
///         <c>M + 1</c>.
///     </para>
///     <para>
///         With non-breakable words allowed, a too-long line is accepted when, after its leading spaces, an
///         optional comment marker (<c>#</c>, repeated, and the character after it) or sequence marker
///         (<c>-</c> and the character after it) is skipped and the rest of the line contains no space, as for a
///         long URL. A line that consists only of spaces is never accepted. With inline mappings allowed, a
///         too-long line is also accepted when it is a block mapping entry (optionally after sequence markers)
///         whose value is a scalar that contains no space, such as <c>- key: http://example.org/long/url</c>.
///         The recognition of such an entry covers plain and quoted keys and values on one line; flow
///         collections, anchors, tags, aliases, block scalars, and explicit keys are not accepted as values.
///     </para>
///     <para>
///         The rule instance is immutable and safe for concurrent use; it is synchronous and cannot be canceled.
///     </para>
///     <para>
///         The fix shortens a line only where every value keeps how it is written (<see cref="LineWrapPlanner"/>): it
///         re-wraps comments on lines of their own, breaks plain and quoted scalars at single spaces, re-flows the
///         paragraph of a folded scalar, and breaks flow collections after commas, and only when every line it writes
///         fits. It never rewrites a literal block scalar, a key, or a word, and never moves a comment that stands
///         behind content off its line; such a line has no edits and a reason that the fix run reports. A line that is
///         none of these, such as a long alias, has no fix and no reason. With unsafe fixes, the fold of a quoted
///         value into a folded block scalar carries the breaks in place as its fallback, which the engine applies
///         when it refuses the fold.
///     </para>
/// </remarks>
internal sealed class LineLengthRule : IFixableRule
{
    /// <summary>
    ///     The longest accepted line, in characters.
    /// </summary>
    private readonly int _max;

    /// <summary>
    ///     Whether a too-long line that contains no space is accepted.
    /// </summary>
    private readonly bool _allowNonBreakableWords;

    /// <summary>
    ///     Whether a too-long mapping entry with a value that contains no space is accepted.
    /// </summary>
    private readonly bool _allowNonBreakableInlineMappings;

    /// <summary>
    ///     Initializes a new instance of the <see cref="LineLengthRule"/> class.
    /// </summary>
    /// <param name="max">The longest accepted line, in characters.</param>
    /// <param name="allowNonBreakableWords">Whether a too-long line that contains no space is accepted. Already includes the effect of the inline mapping option.</param>
    /// <param name="allowNonBreakableInlineMappings">Whether a too-long mapping entry with a value that contains no space is accepted.</param>
    private LineLengthRule(int max, bool allowNonBreakableWords, bool allowNonBreakableInlineMappings)
    {
        _max = max;
        _allowNonBreakableWords = allowNonBreakableWords;
        _allowNonBreakableInlineMappings = allowNonBreakableInlineMappings;
    }

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts the options
    ///     <c>max</c>, <c>allow-non-breakable-words</c>, and <c>allow-non-breakable-inline-mappings</c>.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("line-length", options =>
    {
        var reader = new OptionReader(options, "max", "allow-non-breakable-words", "allow-non-breakable-inline-mappings");
        var max = reader.ReadInteger("max", 80);
        var words = reader.ReadBoolean("allow-non-breakable-words", true);
        var inlineMappings = reader.ReadBoolean("allow-non-breakable-inline-mappings", false);

        // Allowing inline mappings implies allowing non-breakable words
        return RuleCreation.FromReader(reader, () => new LineLengthRule(max, words || inlineMappings, inlineMappings));
    }, RuleFixability.Partial);

    /// <inheritdoc/>
    public string Id => "line-length";

    /// <summary>
    ///     Gets the longest allowed line, in code points.
    /// </summary>
    public int MaxLength => _max;

    /// <inheritdoc/>
    public FixPhase Phase => FixPhase.Wrapping;

    /// <inheritdoc/>
    public DataRelaxation Relaxation => DataRelaxation.None;

    /// <inheritdoc/>
    public FixSafety Safety => FixSafety.Safe;

    /// <inheritdoc/>
    public IEnumerable<RuleFinding> Check(SourceDocument document)
    {
        // Validate eagerly: an iterator method would only throw when the sequence is first enumerated
        ArgumentNullException.ThrowIfNull(document);
        return CheckLines(document);
    }

    /// <inheritdoc/>
    public IEnumerable<RuleFix> Analyze(SourceDocument document, FixContext context)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(context);
        return AnalyzeLines(document, context);
    }

    /// <summary>
    ///     Finds the lines that are too long.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <returns>One finding per line that is too long and not accepted, in line order.</returns>
    private IEnumerable<RuleFinding> CheckLines(SourceDocument document)
    {
        foreach (var line in document.Lines.Where(l => l.Length > _max && !IsAccepted(l.Text)))
        {
            yield return new RuleFinding(line.Number, _max + 1, $"line too long ({line.Length} > {_max} characters)");
        }
    }

    /// <summary>
    ///     Finds the lines that are too long and plans the edits that shorten them.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <param name="context">The context that gives the line terminator to write.</param>
    /// <returns>
    ///     One fix per line that is too long and not accepted, in line order; a line without a way to shorten it has no
    ///     edits, and a reason when the planner gives one.
    /// </returns>
    private IEnumerable<RuleFix> AnalyzeLines(SourceDocument document, FixContext context)
    {
        // The planner reads the tokens of the document, so it is only created when a line needs it
        LineWrapPlanner? planner = null;
        foreach (var finding in CheckLines(document))
        {
            planner ??= new LineWrapPlanner(document, _max, IsAccepted, context);
            var plan = planner.Plan(document.Lines[finding.Line - 1]);
            yield return new RuleFix(finding, plan.Edits) { Safety = plan.Safety, Reason = plan.Reason, Fallback = plan.Fallback ?? [] };
        }
    }

    /// <summary>
    ///     Determines whether a line that is too long is accepted because it cannot be broken.
    /// </summary>
    /// <param name="text">The text of the line.</param>
    /// <returns><see langword="true"/> when the line is accepted; otherwise <see langword="false"/>.</returns>
    private bool IsAccepted(string text)
    {
        if (!_allowNonBreakableWords)
        {
            return false;
        }

        // Skip the indentation; a line of only spaces has nothing that could not be broken
        var start = 0;
        while (start < text.Length && text[start] == ' ')
        {
            start++;
        }

        if (start == text.Length)
        {
            return false;
        }

        start = SkipMarker(text, start);

        // A line without a space after the marker is one word, such as a long URL
        if (start >= text.Length || text.IndexOf(' ', start) < 0)
        {
            return true;
        }

        return _allowNonBreakableInlineMappings && InlineMappingScanner.HasNonBreakableValue(text);
    }

    /// <summary>
    ///     Skips a comment marker or a sequence marker at the start of the content of a line.
    /// </summary>
    /// <param name="text">The text of the line.</param>
    /// <param name="start">The index of the first character after the indentation.</param>
    /// <returns>The index after the marker and the character that follows it, or <paramref name="start"/> when there is no marker.</returns>
    private static int SkipMarker(string text, int start)
    {
        if (text[start] == '#')
        {
            // A comment marker may be repeated, as in "###"
            while (start < text.Length && text[start] == '#')
            {
                start++;
            }

            return start + 1;
        }

        return text[start] == '-' ? start + 2 : start;
    }
}
