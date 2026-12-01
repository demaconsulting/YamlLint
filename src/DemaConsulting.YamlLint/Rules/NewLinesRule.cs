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
///     rule instance is immutable and safe for concurrent use; it is synchronous and cannot be canceled.
/// </remarks>
internal sealed class NewLinesRule : ILintRule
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
    });

    /// <inheritdoc/>
    public string Id => "new-lines";

    /// <inheritdoc/>
    public IEnumerable<RuleFinding> Check(SourceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        // One finding per document, at the first line that ends differently; an unterminated last line is not a mismatch
        var mismatch = document.Lines.FirstOrDefault(
            line => line.Terminator.Length > 0 && !string.Equals(line.Terminator, _expected, StringComparison.Ordinal));
        if (mismatch is null)
        {
            return [];
        }

        // The message shows the expected terminator with visible escapes, as yamllint does
        var shown = _expected.Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);
        return [new RuleFinding(mismatch.Number, mismatch.Length + 1, $"wrong new line character: expected {shown}")];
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
