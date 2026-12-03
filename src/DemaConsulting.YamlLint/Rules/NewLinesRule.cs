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
///     The <c>new-lines</c> rule: every line must end with the line terminator that the <c>type</c> option names.
/// </summary>
/// <remarks>
///     The option <c>type</c> is <c>unix</c> (a line feed, the default), <c>dos</c> (a carriage return and a line
///     feed), or <c>platform</c> (<see cref="Environment.NewLine"/> of the machine that runs the check). The rule
///     reports <c>wrong new line character: expected \n</c> (or <c>\r\n</c>, written with backslashes as shown) once
///     per document, at the first line whose terminator differs, in the column just after its last character. A
///     last line without a terminator is not a mismatch; the rule <c>new-line-at-end-of-file</c> covers it. The
///     rule instance is immutable and safe for concurrent use; it is synchronous and cannot be canceled. The fix
///     gives every line the expected terminator.
/// </remarks>
internal sealed class NewLinesRule : IFixableRule
{
    /// <summary>
    ///     The option value that selects the line feed terminator.
    /// </summary>
    private const string Unix = "unix";

    /// <summary>
    ///     The option value that selects the carriage return and line feed terminator.
    /// </summary>
    private const string Dos = "dos";

    /// <summary>
    ///     The option value that selects the terminator of the machine that runs the check.
    /// </summary>
    private const string Platform = "platform";

    /// <summary>
    ///     The terminator that every line must have.
    /// </summary>
    private readonly string _expected;

    /// <summary>
    ///     Initializes a new instance of the <see cref="NewLinesRule"/> class.
    /// </summary>
    /// <param name="expected">The terminator that every line must have: a line feed, or a carriage return and line feed.</param>
    private NewLinesRule(string expected) => _expected = expected;

    /// <summary>
    ///     Gets the descriptor that registers the rule with the catalog. The rule accepts the option
    ///     <c>type</c>, which defaults to <c>unix</c>.
    /// </summary>
    public static RuleDescriptor Descriptor { get; } = new("new-lines", options =>
    {
        var reader = new OptionReader(options, "type");
        var type = reader.ReadChoice("type", Unix, Unix, Dos, Platform);
        return RuleCreation.FromReader(reader, () => new NewLinesRule(ExpectedTerminator(type)));
    }, RuleFixability.Full);

    /// <inheritdoc/>
    public string Id => "new-lines";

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
    ///     Finds the first line that ends differently and the edits that give every line the expected terminator.
    /// </summary>
    /// <param name="document">The document to check.</param>
    /// <returns>The one fix of the document, or nothing when every terminator is the expected one.</returns>
    private List<RuleFix> AnalyzeLines(SourceDocument document)
    {
        // One finding per document, at the first line that ends differently; an unterminated last line is not a mismatch
        var mismatches = document.Lines
            .Where(line => line.Terminator.Length > 0 && !string.Equals(line.Terminator, _expected, StringComparison.Ordinal))
            .ToList();
        if (mismatches.Count == 0)
        {
            return [];
        }

        // The message shows the expected terminator with visible escapes, as yamllint does
        var first = mismatches[0];
        var shown = _expected.Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);
        var finding = new RuleFinding(first.Number, first.Length + 1, $"wrong new line character: expected {shown}");

        // The fix replaces every wrong terminator, so that the one finding stands for all of them
        var edits = mismatches.Select(line =>
            TextEdit.Replace(line.StartIndex + line.Text.Length, line.StartIndex + line.Text.Length + line.Terminator.Length, _expected));
        return [new RuleFix(finding, [.. edits])];
    }

    /// <summary>
    ///     Gets the terminator that an option value selects.
    /// </summary>
    /// <param name="type">The validated option value.</param>
    /// <returns>The terminator, which for <c>platform</c> is the one of the running machine.</returns>
    private static string ExpectedTerminator(string type) => type switch
    {
        Dos => "\r\n",
        Platform => Environment.NewLine,
        _ => "\n"
    };
}
