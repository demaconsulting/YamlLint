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

using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.Linting;
using DemaConsulting.YamlLint.Rules;

namespace DemaConsulting.YamlLint.Tests.TestSupport;

/// <summary>
///     A rule that is driven by a delegate, so that a test can make the fixing engine meet any combination of
///     fixes, phases, and data relaxations without depending on the behavior of a real rule.
/// </summary>
internal sealed class FakeFixableRule : IFixableRule
{
    /// <summary>
    ///     The function that produces the fixes of a document.
    /// </summary>
    private readonly Func<SourceDocument, FixContext, IEnumerable<RuleFix>> _analyze;

    /// <summary>
    ///     Initializes a new instance of the <see cref="FakeFixableRule"/> class.
    /// </summary>
    /// <param name="id">The rule identifier.</param>
    /// <param name="phase">The phase of the fixes.</param>
    /// <param name="relaxation">The data relaxation that the rule declares.</param>
    /// <param name="analyze">The function that produces the fixes of a document.</param>
    /// <param name="safety">Whether the fixes are applied by default; the default is <see cref="FixSafety.Safe"/>.</param>
    public FakeFixableRule(
        string id,
        FixPhase phase,
        DataRelaxation relaxation,
        Func<SourceDocument, FixContext, IEnumerable<RuleFix>> analyze,
        FixSafety safety = FixSafety.Safe)
    {
        Id = id;
        Phase = phase;
        Relaxation = relaxation;
        Safety = safety;
        _analyze = analyze;
    }

    /// <inheritdoc/>
    public string Id { get; }

    /// <inheritdoc/>
    public FixPhase Phase { get; }

    /// <inheritdoc/>
    public DataRelaxation Relaxation { get; }

    /// <inheritdoc/>
    public FixSafety Safety { get; }

    /// <inheritdoc/>
    public IEnumerable<RuleFinding> Check(SourceDocument document) =>
        Analyze(document, FixContext.For(document)).Select(fix => fix.Finding);

    /// <inheritdoc/>
    public IEnumerable<RuleFix> Analyze(SourceDocument document, FixContext context) => _analyze(document, context);

    /// <summary>
    ///     Creates a rule that reports and replaces every occurrence of a text.
    /// </summary>
    /// <param name="id">The rule identifier.</param>
    /// <param name="find">The text to find; the replacement must not contain it, or the rule never ends.</param>
    /// <param name="replacement">The text to put in its place.</param>
    /// <param name="phase">The phase of the fixes.</param>
    /// <param name="relaxation">The data relaxation that the rule declares.</param>
    /// <param name="safety">Whether the fixes are applied by default; the default is <see cref="FixSafety.Safe"/>.</param>
    /// <returns>The rule.</returns>
    public static FakeFixableRule Replacing(
        string id,
        string find,
        string replacement,
        FixPhase phase = FixPhase.Layout,
        DataRelaxation relaxation = DataRelaxation.None,
        FixSafety safety = FixSafety.Safe) =>
        new(
            id,
            phase,
            relaxation,
            (document, _) => OccurrencesOf(document.Text, find).Select(offset =>
                RuleFix.Of(FindingAt(document.Text, offset, id + " found"), TextEdit.Replace(offset, offset + find.Length, replacement))),
            safety);

    /// <summary>
    ///     Creates a rule that reports a finding for every occurrence of a text and has no fix for it.
    /// </summary>
    /// <param name="id">The rule identifier.</param>
    /// <param name="find">The text to find.</param>
    /// <param name="reason">The reason that the rule gives for leaving the finding, or <see langword="null"/> for none.</param>
    /// <returns>The rule.</returns>
    public static FakeFixableRule Reporting(string id, string find, string? reason = null) =>
        new(
            id,
            FixPhase.Layout,
            DataRelaxation.None,
            (document, _) => OccurrencesOf(document.Text, find).Select(offset =>
                reason is null
                    ? RuleFix.Unfixable(FindingAt(document.Text, offset, id + " found"))
                    : RuleFix.Unfixable(FindingAt(document.Text, offset, id + " found"), reason)));

    /// <summary>
    ///     Creates the configuration of a rule at error level without ignore patterns.
    /// </summary>
    /// <param name="rule">The rule.</param>
    /// <returns>The configured rule.</returns>
    public static ConfiguredRule Configure(ILintRule rule) => new(rule, RuleLevel.Error, null);

    /// <summary>
    ///     Finds the offsets of the occurrences of a text.
    /// </summary>
    /// <param name="text">The text to search.</param>
    /// <param name="find">The text to find.</param>
    /// <returns>The offsets of the non-overlapping occurrences, in text order.</returns>
    public static IEnumerable<int> OccurrencesOf(string text, string find)
    {
        var index = text.IndexOf(find, StringComparison.Ordinal);
        while (index >= 0)
        {
            yield return index;
            index = text.IndexOf(find, index + find.Length, StringComparison.Ordinal);
        }
    }

    /// <summary>
    ///     Creates the finding for an offset of a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="offset">The offset of the problem.</param>
    /// <param name="message">The message of the finding.</param>
    /// <returns>The finding with the 1-based line and column of the offset.</returns>
    public static RuleFinding FindingAt(string text, int offset, string message)
    {
        var before = text[..offset];
        var line = before.Count(c => c == '\n') + 1;
        var column = offset - (before.LastIndexOf('\n') + 1) + 1;
        return new RuleFinding(line, column, message);
    }
}
