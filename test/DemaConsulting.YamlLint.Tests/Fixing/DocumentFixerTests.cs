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
using DemaConsulting.YamlLint.FileSelection;
using DemaConsulting.YamlLint.Fixing;
using DemaConsulting.YamlLint.Linting;
using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Fixing;

/// <summary>
///     Unit tests for <see cref="DocumentFixer"/>, run with real rules and with fake rules that make the engine
///     meet every combination of phases, overlaps, refusals, and relaxations.
/// </summary>
public class DocumentFixerTests
{
    /// <summary>
    ///     Fixes a text with the given rules.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="rules">The configured rules.</param>
    /// <param name="options">The options; <see langword="null"/> means the default.</param>
    /// <param name="ignorePath">The path that the ignore patterns of the rules are matched against.</param>
    /// <param name="cancellationToken">The cancellation token; <see langword="null"/> means the one of the running test.</param>
    /// <returns>The outcome.</returns>
    private static FixOutcome Fix(
        string text,
        IReadOnlyList<ConfiguredRule> rules,
        FixOptions? options = null,
        string? ignorePath = "a.yaml",
        CancellationToken? cancellationToken = null) =>
        DocumentFixer.Fix("a.yaml", text, ignorePath, rules, options ?? FixOptions.Default, cancellationToken ?? TestContext.Current.CancellationToken);

    /// <summary>
    ///     Creates the real rules that settings enable.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <returns>The configured rules.</returns>
    private static IReadOnlyList<ConfiguredRule> Real(YamlLintSettings settings) => DocumentLinter.Configure(settings);

    /// <summary>
    ///     Creates the configuration of fake rules, in the given order.
    /// </summary>
    /// <param name="rules">The rules.</param>
    /// <returns>The configured rules.</returns>
    private static IReadOnlyList<ConfiguredRule> Fakes(params FakeFixableRule[] rules) =>
        [.. rules.Select(FakeFixableRule.Configure)];

    /// <summary>
    ///     The options that enable the unsafe fixes, which the fake rules with a relaxation need.
    /// </summary>
    private static readonly FixOptions WithUnsafeFixes = new() { UnsafeFixes = true };

    /// <summary>
    ///     Combines the relaxations that a fake rule declares.
    /// </summary>
    /// <param name="keyOrder">Whether the key order relaxation is declared.</param>
    /// <param name="yaml12Values">Whether the YAML 1.2 values relaxation is declared.</param>
    /// <returns>The flags.</returns>
    private static DataRelaxation Relaxation(bool keyOrder, bool yaml12Values) =>
        (keyOrder ? DataRelaxation.KeyOrder : DataRelaxation.None) | (yaml12Values ? DataRelaxation.Yaml12Values : DataRelaxation.None);

    /// <summary>
    ///     Gets the safety of a fake rule: a rule that declares a relaxation is unsafe.
    /// </summary>
    /// <param name="relaxation">The relaxation.</param>
    /// <returns>The safety.</returns>
    private static FixSafety SafetyOf(DataRelaxation relaxation) =>
        relaxation == DataRelaxation.None ? FixSafety.Safe : FixSafety.Unsafe;

    /// <summary>
    ///     Creates a rule that replaces the whole text by another text while the text is the given one.
    /// </summary>
    /// <param name="id">The rule identifier.</param>
    /// <param name="from">The text that the rule fixes.</param>
    /// <param name="to">The text that the rule writes.</param>
    /// <param name="relaxation">The data relaxation that the rule declares.</param>
    /// <returns>The rule.</returns>
    private static FakeFixableRule RewritingWholeText(string id, string from, string to, DataRelaxation relaxation) =>
        new(
            id,
            FixPhase.Layout,
            relaxation,
            (document, _) => document.Text == from
                ? [RuleFix.Of(new RuleFinding(1, 1, id + " found"), TextEdit.Replace(0, from.Length, to))]
                : [],
            SafetyOf(relaxation));

    /// <summary>
    ///     Creates a rule that replaces the first occurrence of a text by another text, while the text occurs.
    /// </summary>
    /// <param name="id">The rule identifier.</param>
    /// <param name="from">The text that the rule replaces.</param>
    /// <param name="to">The replacement.</param>
    /// <param name="relaxation">The data relaxation that the rule declares.</param>
    /// <returns>The rule.</returns>
    private static FakeFixableRule ReplacingFirst(string id, string from, string to, DataRelaxation relaxation) =>
        new(
            id,
            FixPhase.Layout,
            relaxation,
            (document, _) =>
            {
                var offset = document.Text.IndexOf(from, StringComparison.Ordinal);
                return offset < 0
                    ? []
                    : [RuleFix.Of(FakeFixableRule.FindingAt(document.Text, offset, id + " found"), TextEdit.Replace(offset, offset + from.Length, to))];
            },
            SafetyOf(relaxation));
    /// <summary>
    ///     Creates a rule that makes the first line one character longer, until it has five characters.
    /// </summary>
    /// <param name="onAnalyze">An action that is called every time the rule checks a document.</param>
    /// <returns>The rule.</returns>
    private static FakeFixableRule Growing(Action? onAnalyze = null) =>
        new(
            "grow",
            FixPhase.Layout,
            DataRelaxation.None,
            (document, _) =>
            {
                onAnalyze?.Invoke();
                var end = document.Text.IndexOf('\n', StringComparison.Ordinal);
                return end < 5 ? [RuleFix.Of(FakeFixableRule.FindingAt(document.Text, end, "grow"), TextEdit.Insert(end, "x"))] : [];
            });

    /// <summary>
    ///     Validates that a document without a fixable problem comes back unchanged after no pass.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_NoProblem_ReturnsTextUnchangedWithoutPasses()
    {
        // Arrange: a clean document and the trailing-spaces rule
        const string text = "a: 1\nb: 2\n";

        // Act: fix
        var outcome = Fix(text, Real(FixSupport.Only("trailing-spaces")));

        // Assert: nothing happened
        Assert.Multiple(
            () => Assert.Equal(text, outcome.Text),
            () => Assert.Equal(0, outcome.Passes),
            () => Assert.False(outcome.ReachedPassLimit),
            () => Assert.Empty(outcome.Applied),
            () => Assert.Empty(outcome.Refused),
            () => Assert.Empty(outcome.Remaining));
    }

    /// <summary>
    ///     Validates that an empty document comes back unchanged.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_EmptyText_ReturnsEmptyText()
    {
        // Arrange: an empty document

        // Act: fix
        var outcome = Fix(string.Empty, Real(FixSupport.Only("trailing-spaces")));

        // Assert: nothing happened
        Assert.Multiple(
            () => Assert.Equal(string.Empty, outcome.Text),
            () => Assert.Equal(0, outcome.Passes),
            () => Assert.Empty(outcome.Remaining));
    }

    /// <summary>
    ///     Validates that a problem without a fix is reported and not changed.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_ProblemWithoutFix_IsRemainingAndUnfixable()
    {
        // Arrange: a rule that reports a finding without a fix
        const string text = "a: x\n";
        var rules = Fakes(FakeFixableRule.Reporting("report", "x"));

        // Act: fix
        var outcome = Fix(text, rules);

        // Assert: the text is unchanged and the problem remains, marked as not fixable
        var problem = Assert.Single(outcome.Remaining);
        Assert.Multiple(
            () => Assert.Equal(text, outcome.Text),
            () => Assert.Equal(0, outcome.Passes),
            () => Assert.Empty(outcome.Applied),
            () => Assert.Equal("report", problem.RuleId),
            () => Assert.Equal((1, 4), (problem.Line, problem.Column)),
            () => Assert.False(problem.Fixable));
    }

    /// <summary>
    ///     Validates that all fixes that do not overlap are applied by one pass.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_SeveralFixableProblems_AreFixedInOnePass()
    {
        // Arrange: three lines with trailing spaces
        var text = Yaml.Lines("a: 1  ", "b: 2 ", "c: 3 # c\t");

        // Act: fix
        var outcome = Fix(text, Real(FixSupport.Only("trailing-spaces")));

        // Assert: one pass fixed all three problems
        Assert.Multiple(
            () => Assert.Equal(Yaml.Lines("a: 1", "b: 2", "c: 3 # c"), outcome.Text),
            () => Assert.Equal(1, outcome.Passes),
            () => Assert.Equal(3, outcome.Applied.Count),
            () => Assert.All(outcome.Applied, applied => Assert.Equal(1, applied.Pass)),
            () => Assert.Empty(outcome.Refused),
            () => Assert.Empty(outcome.Remaining));
    }

    /// <summary>
    ///     Validates that an applied fix carries the rule, the position, the message, and the pass of its problem.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_AppliedFix_CarriesRulePositionMessageAndPass()
    {
        // Arrange: a document with one trailing space on the second line
        var text = Yaml.Lines("a: 1", "b: 2  ");

        // Act: fix
        var outcome = Fix(text, Real(FixSupport.Only("trailing-spaces")));

        // Assert: the fix is that of the problem that the linter reports
        var problem = Assert.Single(DocumentLinter.Lint(SourceDocument.Create(text), "a.yaml", "a.yaml", Real(FixSupport.Only("trailing-spaces"))));
        Assert.Equal(
            [new AppliedFix("trailing-spaces", 2, 5, problem.Message, 1)],
            outcome.Applied);
    }

    /// <summary>
    ///     Validates that a fix whose edits are all no-ops is dropped, so that the loop ends at once.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_FixWithOnlyNoOpEdits_IsDroppedWithoutPass()
    {
        // Arrange: a rule that always replaces a character with itself
        const string text = "a: 1\n";
        var rule = new FakeFixableRule(
            "noop",
            FixPhase.Layout,
            DataRelaxation.None,
            (document, _) => [RuleFix.Of(FakeFixableRule.FindingAt(document.Text, 0, "noop"), TextEdit.Replace(0, 1, "a"))]);

        // Act: fix
        var outcome = Fix(text, Fakes(rule));

        // Assert: no pass was made, the problem remains, and it is still marked as fixable
        var problem = Assert.Single(outcome.Remaining);
        Assert.Multiple(
            () => Assert.Equal(text, outcome.Text),
            () => Assert.Equal(0, outcome.Passes),
            () => Assert.Empty(outcome.Applied),
            () => Assert.Empty(outcome.Refused),
            () => Assert.False(outcome.ReachedPassLimit),
            () => Assert.True(problem.Fixable));
    }

    /// <summary>
    ///     Validates that a fix with a no-op edit and a real edit is still applied.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_FixWithNoOpAndRealEdit_IsApplied()
    {
        // Arrange: a rule that changes the comment word b to c and also replaces a with a
        const string text = "# a b\nx: 1\n";
        var rule = new FakeFixableRule(
            "mixed",
            FixPhase.Layout,
            DataRelaxation.None,
            (document, _) => document.Text.StartsWith("# a b", StringComparison.Ordinal)
                ? [RuleFix.Of(new RuleFinding(1, 3, "mixed"), TextEdit.Replace(2, 3, "a"), TextEdit.Replace(4, 5, "c"))]
                : []);

        // Act: fix
        var outcome = Fix(text, Fakes(rule));

        // Assert: both edits belong to the one fix, which is applied
        Assert.Multiple(
            () => Assert.Equal("# a c\nx: 1\n", outcome.Text),
            () => Assert.Equal(1, outcome.Passes),
            () => Assert.Single(outcome.Applied));
    }

    /// <summary>
    ///     Validates that a fix that would change the data is refused and listed, and leaves the text as it was.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_FixChangesData_IsRefusedAndTextUnchanged()
    {
        // Arrange: a rule that changes the value 1 to 2
        const string text = "a: 1\n";
        var rules = Fakes(FakeFixableRule.Replacing("breaker", "1", "2"));

        // Act: fix
        var outcome = Fix(text, rules);

        // Assert: the fix is refused with its position and a reason, and the problem remains
        var refused = Assert.Single(outcome.Refused);
        var problem = Assert.Single(outcome.Remaining);
        Assert.Multiple(
            () => Assert.Equal(text, outcome.Text),
            () => Assert.Equal(0, outcome.Passes),
            () => Assert.Empty(outcome.Applied),
            () => Assert.Equal(("breaker", 1, 4, "breaker found"), (refused.RuleId, refused.Line, refused.Column, refused.Message)),
            () => Assert.Contains("data", refused.Reason, StringComparison.Ordinal),
            () => Assert.True(problem.Fixable));
    }

    /// <summary>
    ///     Validates that a refused fix does not stop the good fixes of the same pass, whichever side of them it is on.
    /// </summary>
    /// <param name="breakerFirst">Whether the rule that breaks the data comes first in the rule order.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DocumentFixer_Fix_RefusedFixAmongGoodFixes_OthersAreApplied(bool breakerFirst)
    {
        // Arrange: three lines with trailing spaces and a rule that changes the value of the second line
        var text = Yaml.Lines("a: 1  ", "b: 2  ", "c: 3  ");
        var real = Real(FixSupport.Only("trailing-spaces"));
        var breaker = Fakes(FakeFixableRule.Replacing("breaker", "b: 2", "b: 7"));
        IReadOnlyList<ConfiguredRule> rules = breakerFirst ? [.. breaker, .. real] : [.. real, .. breaker];

        // Act: fix
        var outcome = Fix(text, rules);

        // Assert: the three trailing spaces were fixed in one pass, and only the breaker was refused
        Assert.Multiple(
            () => Assert.Equal(Yaml.Lines("a: 1", "b: 2", "c: 3"), outcome.Text),
            () => Assert.Equal(1, outcome.Passes),
            () => Assert.Equal(3, outcome.Applied.Count),
            () => Assert.All(outcome.Applied, applied => Assert.Equal("trailing-spaces", applied.RuleId)),
            () => Assert.Equal(["breaker"], outcome.Refused.Select(refused => refused.RuleId)),
            () => Assert.Equal(["breaker"], outcome.Remaining.Select(problem => problem.RuleId)));
    }

    /// <summary>
    ///     Validates that several refused fixes are all found.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_SeveralRefusedFixes_AreAllListed()
    {
        // Arrange: a rule that changes every value, in a document with one good fix
        var text = Yaml.Lines("a: 1  ", "b: 2", "c: 3");
        var rules = Fakes(FakeFixableRule.Replacing("breaker", "2", "9"), FakeFixableRule.Replacing("other", "3", "8"));
        IReadOnlyList<ConfiguredRule> all = [.. Real(FixSupport.Only("trailing-spaces")), .. rules];

        // Act: fix
        var outcome = Fix(text, all);

        // Assert: both refusals are listed and the good fix is applied
        Assert.Multiple(
            () => Assert.Equal(Yaml.Lines("a: 1", "b: 2", "c: 3"), outcome.Text),
            () => Assert.Equal(["breaker", "other"], outcome.Refused.Select(refused => refused.RuleId)),
            () => Assert.Equal(["trailing-spaces"], outcome.Applied.Select(applied => applied.RuleId)));
    }

    /// <summary>
    ///     Validates that a refused fix of an earlier phase does not stop the fixes of the next phase.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_RefusedFixInEarlierPhase_LaterPhaseIsStillFixed()
    {
        // Arrange: a content rule that changes the data and a layout rule that is fine
        var text = Yaml.Lines("a: 1  ");
        IReadOnlyList<ConfiguredRule> rules =
        [
            .. Fakes(FakeFixableRule.Replacing("breaker", "1", "2", FixPhase.Content)),
            .. Real(FixSupport.Only("trailing-spaces"))
        ];

        // Act: fix
        var outcome = Fix(text, rules);

        // Assert: the layout fix was applied in the first pass and the content fix was refused
        Assert.Multiple(
            () => Assert.Equal(Yaml.Lines("a: 1"), outcome.Text),
            () => Assert.Equal([("trailing-spaces", 1)], outcome.Applied.Select(applied => (applied.RuleId, applied.Pass))),
            () => Assert.Equal(["breaker"], outcome.Refused.Select(refused => refused.RuleId)));
    }

    /// <summary>
    ///     Validates that the fixes are applied by phase, content before layout before wrapping, whatever the order of the rules.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_FixesOfDifferentPhases_AreAppliedInPhaseOrder()
    {
        // Arrange: three rules that edit different words of one comment, with the wrapping rule first
        const string text = "# C1 L1 W1\na: 1\n";
        var rules = Fakes(
            FakeFixableRule.Replacing("wrapping", "W1", "W2", FixPhase.Wrapping),
            FakeFixableRule.Replacing("layout", "L1", "L2", FixPhase.Layout),
            FakeFixableRule.Replacing("content", "C1", "C2", FixPhase.Content));

        // Act: fix
        var outcome = Fix(text, rules);

        // Assert: one pass for each phase, in the order of the phases
        Assert.Multiple(
            () => Assert.Equal("# C2 L2 W2\na: 1\n", outcome.Text),
            () => Assert.Equal(3, outcome.Passes),
            () => Assert.Equal([("content", 1), ("layout", 2), ("wrapping", 3)], outcome.Applied.Select(applied => (applied.RuleId, applied.Pass))));
    }

    /// <summary>
    ///     Validates that fixes of one phase are applied together, in the order of the rules.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_FixesOfOnePhase_AreAppliedInOnePass()
    {
        // Arrange: two layout rules that edit different words
        const string text = "# L1 M1\na: 1\n";
        var rules = Fakes(
            FakeFixableRule.Replacing("second", "M1", "M2"),
            FakeFixableRule.Replacing("first", "L1", "L2"));

        // Act: fix
        var outcome = Fix(text, rules);

        // Assert: one pass applied both, in the order of the rules
        Assert.Multiple(
            () => Assert.Equal("# L2 M2\na: 1\n", outcome.Text),
            () => Assert.Equal(1, outcome.Passes),
            () => Assert.Equal([("second", 1), ("first", 1)], outcome.Applied.Select(applied => (applied.RuleId, applied.Pass))));
    }

    /// <summary>
    ///     Validates that a fix that overlaps an earlier fix waits for the next pass and is then applied on the new text.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_OverlappingFix_WaitsForNextPass()
    {
        // Arrange: a rule that changes aaa to bbb and a rule that changes the words aaa x or bbb x to ddd x
        const string text = "# aaa x\na: 1\n";
        var first = FakeFixableRule.Replacing("first", "aaa", "bbb");
        var second = new FakeFixableRule(
            "second",
            FixPhase.Layout,
            DataRelaxation.None,
            (document, _) => FakeFixableRule.OccurrencesOf(document.Text, "bbb x")
                .Concat(FakeFixableRule.OccurrencesOf(document.Text, "aaa x"))
                .Select(offset => RuleFix.Of(FakeFixableRule.FindingAt(document.Text, offset, "second"), TextEdit.Replace(offset, offset + 5, "ddd x"))));

        // Act: fix
        var outcome = Fix(text, Fakes(first, second));

        // Assert: the first fix was applied in pass 1 and the second one, which overlapped it, in pass 2
        Assert.Multiple(
            () => Assert.Equal("# ddd x\na: 1\n", outcome.Text),
            () => Assert.Equal(2, outcome.Passes),
            () => Assert.Equal([("first", 1), ("second", 2)], outcome.Applied.Select(applied => (applied.RuleId, applied.Pass))));
    }

    /// <summary>
    ///     Validates that a fix that waited behind a refused fix is applied in the same pass.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_FixWaitingBehindRefusedFix_IsAppliedInSamePass()
    {
        // Arrange: a rule that changes the data and overlaps a harmless rule that comes after it
        const string text = "a: 1\n";
        var rules = Fakes(
            FakeFixableRule.Replacing("breaker", "1", "2"),
            FakeFixableRule.Replacing("spacer", "a: 1", "a:  1"));

        // Act: fix
        var outcome = Fix(text, rules);

        // Assert: the harmless fix is applied in pass 1 and the breaker is refused
        Assert.Multiple(
            () => Assert.Equal("a:  1\n", outcome.Text),
            () => Assert.Equal(1, outcome.Passes),
            () => Assert.Equal([("spacer", 1)], outcome.Applied.Select(applied => (applied.RuleId, applied.Pass))),
            () => Assert.Equal(["breaker"], outcome.Refused.Select(refused => refused.RuleId)));
    }

    /// <summary>
    ///     Validates that two rules that undo each other end through the check for a repeated text.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_RulesThatUndoEachOther_StopAtTheCycle()
    {
        // Arrange: a rule that changes a to b and a rule that changes b to a in the same comment
        const string text = "# a\nx: 1\n";
        var rules = Fakes(
            FakeFixableRule.Replacing("to-b", "# a", "# b"),
            FakeFixableRule.Replacing("to-a", "# b", "# a"));

        // Act: fix
        var outcome = Fix(text, rules);

        // Assert: the first change is kept, the change back is not made, and the limit was not the reason to stop
        Assert.Multiple(
            () => Assert.Equal("# b\nx: 1\n", outcome.Text),
            () => Assert.Equal(1, outcome.Passes),
            () => Assert.False(outcome.ReachedPassLimit),
            () => Assert.Equal(["to-b"], outcome.Applied.Select(applied => applied.RuleId)),
            () => Assert.Equal(["to-a"], outcome.Remaining.Select(problem => problem.RuleId)));
    }

    /// <summary>
    ///     Validates that a rule that changes its own text back and forth is stopped by the cycle check.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_RuleThatTogglesText_StopsAtTheCycle()
    {
        // Arrange: a rule that swaps the case of the first letter of a comment
        const string text = "# a\nx: 1\n";
        var rule = new FakeFixableRule(
            "toggle",
            FixPhase.Layout,
            DataRelaxation.None,
            (document, _) => [RuleFix.Of(new RuleFinding(1, 3, "toggle"), TextEdit.Replace(2, 3, document.Text[2] == 'a' ? "A" : "a"))]);

        // Act: fix
        var outcome = Fix(text, Fakes(rule));

        // Assert: one change, then the cycle was found
        Assert.Multiple(
            () => Assert.Equal("# A\nx: 1\n", outcome.Text),
            () => Assert.Equal(1, outcome.Passes),
            () => Assert.False(outcome.ReachedPassLimit));
    }

    /// <summary>
    ///     Validates the pass limit: a run that needs more passes than allowed stops and says so, and a run that needs exactly the limit does not.
    /// </summary>
    /// <param name="maxPasses">The most passes that are allowed.</param>
    /// <param name="expectedPasses">The number of passes that are made.</param>
    /// <param name="expectedLimit">Whether the limit was reached with fixes left.</param>
    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(2, 2, true)]
    [InlineData(3, 3, true)]
    [InlineData(4, 4, false)]
    [InlineData(5, 4, false)]
    [InlineData(10, 4, false)]
    public void DocumentFixer_Fix_RuleThatNeedsFourPasses_HonorsPassLimit(int maxPasses, int expectedPasses, bool expectedLimit)
    {
        // Arrange: a rule that adds one character per pass until the first line has five characters
        const string text = "#\na: 1\n";

        // Act: fix with the limit
        var outcome = Fix(text, Fakes(Growing()), new FixOptions { MaxPasses = maxPasses });

        // Assert: the passes, the flag, and whether a problem is left
        Assert.Multiple(
            () => Assert.Equal(expectedPasses, outcome.Passes),
            () => Assert.Equal(expectedLimit, outcome.ReachedPassLimit),
            () => Assert.Equal(expectedPasses, outcome.Applied.Select(applied => applied.Pass).Distinct().Count()),
            () => Assert.Equal(expectedPasses + 1, outcome.Text.IndexOf('\n', StringComparison.Ordinal)),
            () => Assert.Equal(expectedLimit ? 1 : 0, outcome.Remaining.Count));
    }

    /// <summary>
    ///     Validates that a reordering of keys is refused unless the rule declares that it may reorder keys.
    /// </summary>
    /// <param name="keyOrder">Whether the rule declares the key order relaxation.</param>
    /// <param name="yaml12Values">Whether the rule declares the YAML 1.2 values relaxation.</param>
    /// <param name="expectedApplied">Whether the fix is applied.</param>
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, false)]
    [InlineData(true, true, true)]
    public void DocumentFixer_Fix_KeyReordering_NeedsKeyOrderRelaxation(bool keyOrder, bool yaml12Values, bool expectedApplied)
    {
        // Arrange: a rule that puts the keys of a mapping in order
        const string text = "b: 2\na: 1\n";
        var rule = RewritingWholeText("order", text, "a: 1\nb: 2\n", Relaxation(keyOrder, yaml12Values));

        // Act: fix with the unsafe fixes enabled
        var outcome = Fix(text, Fakes(rule), WithUnsafeFixes);

        // Assert: applied with the key order relaxation, refused without it (the YAML 1.2 relaxation is no permission to reorder)
        Assert.Multiple(
            () => Assert.Equal(expectedApplied ? "a: 1\nb: 2\n" : text, outcome.Text),
            () => Assert.Equal(expectedApplied ? 1 : 0, outcome.Applied.Count),
            () => Assert.Equal(expectedApplied ? 0 : 1, outcome.Refused.Count));
    }

    /// <summary>
    ///     Validates that the fixes of an unsafe rule are not applied, and its problems are reported as fixable only
    ///     with the unsafe fixes, unless the unsafe fixes are enabled.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_UnsafeRuleWithoutUnsafeFixes_LeavesTheTextAndReportsUnsafeFixable()
    {
        // Arrange: a rule that puts the keys of a mapping in order and is unsafe
        const string text = "b: 2\na: 1\n";
        var rule = RewritingWholeText("order", text, "a: 1\nb: 2\n", DataRelaxation.KeyOrder);

        // Act: fix by default, and with the unsafe fixes
        var byDefault = Fix(text, Fakes(rule));
        var withUnsafe = Fix(text, Fakes(rule), WithUnsafeFixes);

        // Assert: nothing happens by default and the problem says why; with the option the fix is applied
        var problem = Assert.Single(byDefault.Remaining);
        Assert.Multiple(
            () => Assert.Equal(text, byDefault.Text),
            () => Assert.Empty(byDefault.Applied),
            () => Assert.Empty(byDefault.Refused),
            () => Assert.False(problem.Fixable),
            () => Assert.True(problem.UnsafeFixable),
            () => Assert.Equal("a: 1\nb: 2\n", withUnsafe.Text),
            () => Assert.Empty(withUnsafe.Remaining));
    }

    /// <summary>
    ///     Validates that a safe rule that declares a relaxation gets none: its fix must keep the data under both
    ///     schemas.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_SafeRuleDeclaringARelaxation_GetsNone()
    {
        // Arrange: a safe rule that reorders keys and declares the key order relaxation anyway
        const string text = "b: 2\na: 1\n";
        var rule = new FakeFixableRule(
            "order",
            FixPhase.Layout,
            DataRelaxation.KeyOrder,
            (document, _) => document.Text == text
                ? [RuleFix.Of(new RuleFinding(1, 1, "order found"), TextEdit.Replace(0, text.Length, "a: 1\nb: 2\n"))]
                : [],
            FixSafety.Safe);

        // Act: fix, with the unsafe fixes enabled
        var outcome = Fix(text, Fakes(rule), WithUnsafeFixes);

        // Assert: the fix is refused
        Assert.Multiple(
            () => Assert.Equal(text, outcome.Text),
            () => Assert.Single(outcome.Refused));
    }

    /// <summary>
    ///     Validates that the relaxation of one rule does not let the fix of a rule without a relaxation reorder keys.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_MixedRelaxedAndStrictFixes_OnlyRelaxedFixMayChangeTheData()
    {
        // Arrange: two mappings; the rule that declares the key order relaxation sorts the first one, and a
        // rule without a relaxation sorts the second one in the same pass
        const string text = "m:\n  b: 2\n  a: 1\nn:\n  d: 4\n  c: 3\n";
        var relaxed = ReplacingFirst("order", "  b: 2\n  a: 1\n", "  a: 1\n  b: 2\n", DataRelaxation.KeyOrder);
        var strict = ReplacingFirst("sneaky", "  d: 4\n  c: 3\n", "  c: 3\n  d: 4\n", DataRelaxation.None);

        // Act: fix
        var outcome = Fix(text, Fakes(relaxed, strict), WithUnsafeFixes);

        // Assert: the relaxed fix is applied, the strict one is refused because it changes the key order
        Assert.Multiple(
            () => Assert.Equal("m:\n  a: 1\n  b: 2\nn:\n  d: 4\n  c: 3\n", outcome.Text),
            () => Assert.Equal(["order"], outcome.Applied.Select(applied => applied.RuleId)),
            () => Assert.Equal(["sneaky"], outcome.Refused.Select(refusedFix => refusedFix.RuleId)));
    }

    /// <summary>
    ///     Validates that fixes of different rules that declare different relaxations each keep to their own declaration.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_FixesOfRulesWithOtherRelaxations_EachNeedTheirOwnRelaxation()
    {
        // Arrange: one rule sorts a mapping and declares only the YAML 1.2 values; another rewrites yes as true
        // and declares the key order relaxation only
        const string text = "m:\n  b: 2\n  a: 1\nn:\n  e: yes\n";
        var sorting = ReplacingFirst("order", "  b: 2\n  a: 1\n", "  a: 1\n  b: 2\n", DataRelaxation.Yaml12Values);
        var rewriting = ReplacingFirst("truthy", "  e: yes\n", "  e: true\n", DataRelaxation.KeyOrder);

        // Act: fix
        var outcome = Fix(text, Fakes(sorting, rewriting), WithUnsafeFixes);

        // Assert: both fixes are refused, because neither rule declared what its fix changes
        Assert.Multiple(
            () => Assert.Equal(text, outcome.Text),
            () => Assert.Empty(outcome.Applied),
            () => Assert.Equal(2, outcome.Refused.Count));
    }

    /// <summary>
    ///     Validates that fixes of different rules are all applied when each declares the relaxation that it needs.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_FixesOfRulesWithTheirOwnRelaxations_AreAppliedTogether()
    {
        // Arrange: one rule sorts a mapping and another rewrites a value, each declaring what it needs
        const string text = "m:\n  b: 2\n  a: 1\nn:\n  e: yes\n";
        var sorting = ReplacingFirst("order", "  b: 2\n  a: 1\n", "  a: 1\n  b: 2\n", DataRelaxation.KeyOrder);
        var rewriting = ReplacingFirst("truthy", "  e: yes\n", "  e: true\n", DataRelaxation.Yaml12Values);

        // Act: fix
        var outcome = Fix(text, Fakes(sorting, rewriting), WithUnsafeFixes);

        // Assert: both are applied in the first pass
        Assert.Multiple(
            () => Assert.Equal("m:\n  a: 1\n  b: 2\nn:\n  e: true\n", outcome.Text),
            () => Assert.Equal(1, outcome.Passes),
            () => Assert.Empty(outcome.Refused));
    }

    /// <summary>
    ///     Validates that a value rewrite that changes the YAML 1.2 reading is refused unless the rule declares it.
    /// </summary>
    /// <param name="keyOrder">Whether the rule declares the key order relaxation.</param>
    /// <param name="yaml12Values">Whether the rule declares the YAML 1.2 values relaxation.</param>
    /// <param name="expectedApplied">Whether the fix is applied.</param>
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    public void DocumentFixer_Fix_ValueRewriteKeepingYamlOneOne_NeedsYaml12ValuesRelaxation(bool keyOrder, bool yaml12Values, bool expectedApplied)
    {
        // Arrange: a rule that writes yes as true, which is the same value for yamllint and another value in YAML 1.2
        const string text = "a: yes\n";
        var rule = RewritingWholeText("truthy", text, "a: true\n", Relaxation(keyOrder, yaml12Values));

        // Act: fix
        var outcome = Fix(text, Fakes(rule), WithUnsafeFixes);

        // Assert: applied with the YAML 1.2 values relaxation, refused without it
        Assert.Multiple(
            () => Assert.Equal(expectedApplied ? "a: true\n" : text, outcome.Text),
            () => Assert.Equal(expectedApplied ? 1 : 0, outcome.Applied.Count),
            () => Assert.Equal(expectedApplied ? 0 : 1, outcome.Refused.Count));
    }

    /// <summary>
    ///     Validates that a safe rule is held to the data of both schemas.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_SafeRuleChangingTheYamlOneTwoReading_IsRefused()
    {
        // Arrange: a safe rule that writes yes as true
        const string text = "a: yes\n";
        var rule = RewritingWholeText("safe", text, "a: true\n", DataRelaxation.None);

        // Act: fix, with the unsafe fixes enabled
        var outcome = Fix(text, Fakes(rule), WithUnsafeFixes);

        // Assert: the YAML 1.2 reading of the data changed, so the fix is refused
        Assert.Multiple(
            () => Assert.Equal(text, outcome.Text),
            () => Assert.Single(outcome.Refused));
    }

    /// <summary>
    ///     Validates that the removal of a duplicate key is refused whatever the rule declares: no fix may delete an entry.
    /// </summary>
    /// <param name="keyOrder">Whether the rule declares the key order relaxation.</param>
    /// <param name="yaml12Values">Whether the rule declares the YAML 1.2 values relaxation.</param>
    /// <param name="keepLast">Whether the rule keeps the last entry, as a loader does, instead of the first.</param>
    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    [InlineData(true, true, false)]
    public void DocumentFixer_Fix_DuplicateKeyRemoval_IsRefusedWithEveryRelaxation(bool keyOrder, bool yaml12Values, bool keepLast)
    {
        // Arrange: a rule that removes one of two entries with the same key
        const string text = "a: 1\na: 2\n";
        var rule = RewritingWholeText("dedupe", text, keepLast ? "a: 2\n" : "a: 1\n", Relaxation(keyOrder, yaml12Values));

        // Act: fix
        var outcome = Fix(text, Fakes(rule), WithUnsafeFixes);

        // Assert: refused
        Assert.Multiple(
            () => Assert.Equal(text, outcome.Text),
            () => Assert.Empty(outcome.Applied),
            () => Assert.Single(outcome.Refused));
    }

    /// <summary>
    ///     Validates that a document with a syntax error is never changed and that its problems are not fixable.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_SyntaxError_IsNeverChanged()
    {
        // Arrange: a document that does not parse and has a trailing space, with a real and a fake rule that would fix it
        var text = Yaml.Lines("a: [1, 2  ", "b: x");
        IReadOnlyList<ConfiguredRule> rules =
        [
            .. Real(FixSupport.Only("trailing-spaces")),
            .. Fakes(FakeFixableRule.Replacing("fake", "x", "y"))
        ];

        // Act: fix
        var outcome = Fix(text, rules);

        // Assert: the text is unchanged and every problem, the syntax problem included, is marked as not fixable
        Assert.Multiple(
            () => Assert.Equal(text, outcome.Text),
            () => Assert.Equal(0, outcome.Passes),
            () => Assert.Empty(outcome.Applied),
            () => Assert.Empty(outcome.Refused),
            () => Assert.Contains(outcome.Remaining, problem => problem.RuleId == "syntax"),
            () => Assert.Contains(outcome.Remaining, problem => problem.RuleId == "trailing-spaces"),
            () => Assert.All(outcome.Remaining, problem => Assert.False(problem.Fixable)));
    }

    /// <summary>
    ///     Validates that a document that becomes unparsable through a fix is never produced: the fix is refused.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_FixBreaksSyntax_IsRefused()
    {
        // Arrange: a rule that deletes the closing bracket of a flow sequence
        const string text = "a: [1, 2]\n";
        var rules = Fakes(FakeFixableRule.Replacing("breaker", "]", string.Empty));

        // Act: fix
        var outcome = Fix(text, rules);

        // Assert: the fix is refused
        Assert.Multiple(
            () => Assert.Equal(text, outcome.Text),
            () => Assert.Equal(["breaker"], outcome.Refused.Select(refused => refused.RuleId)));
    }

    /// <summary>
    ///     Validates that a disable-line directive stops the fix of the line it is on and only that line.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_DisableLineDirective_SkipsThatLine()
    {
        // Arrange: two lines with extra spaces after the colon, the first with a directive
        var text = Yaml.Lines("a:   1   # yamllint disable-line rule:colons", "b:   2");

        // Act: fix
        var outcome = Fix(text, Real(FixSupport.Only("colons")));

        // Assert: only the second line is fixed
        Assert.Equal(Yaml.Lines("a:   1   # yamllint disable-line rule:colons", "b: 2"), outcome.Text);
    }

    /// <summary>
    ///     Validates that a disable-file directive on the first line leaves the file alone and reports nothing.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_DisableFileDirective_LeavesFileAlone()
    {
        // Arrange: a file that is disabled and has a trailing space
        var text = Yaml.Lines("# yamllint disable-file", "a: 1  ");

        // Act: fix
        var outcome = Fix(text, Real(FixSupport.Only("trailing-spaces")));

        // Assert: nothing is changed and nothing is reported
        Assert.Multiple(
            () => Assert.Equal(text, outcome.Text),
            () => Assert.Equal(0, outcome.Passes),
            () => Assert.Empty(outcome.Remaining));
    }

    /// <summary>
    ///     Validates that a disable and enable block skips the lines between them for the named rule only.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_DisableBlockForRule_SkipsOnlyThatRule()
    {
        // Arrange: lines with trailing spaces and extra spaces after a colon, inside a block that disables the colons rule
        var text = Yaml.Lines(
            "# yamllint disable rule:colons",
            "a:   1  ",
            "# yamllint enable rule:colons",
            "b:   2  ");
        var settings = FixSupport.Only("colons")
            .WithRule("trailing-spaces", RuleSettings.Enable());

        // Act: fix
        var outcome = Fix(text, Real(settings));

        // Assert: the trailing spaces are removed everywhere and the colons only after the block
        Assert.Equal(
            Yaml.Lines("# yamllint disable rule:colons", "a:   1", "# yamllint enable rule:colons", "b: 2"),
            outcome.Text);
    }

    /// <summary>
    ///     Validates that a directive without rules disables every rule for its lines.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_DisableBlockForAllRules_SkipsEveryRule()
    {
        // Arrange: a block that disables everything, then a line with a trailing space
        var text = Yaml.Lines("# yamllint disable", "a: 1  ", "# yamllint enable", "b: 2  ");

        // Act: fix
        var outcome = Fix(text, Real(FixSupport.Only("trailing-spaces")));

        // Assert: only the line outside the block is fixed
        Assert.Equal(Yaml.Lines("# yamllint disable", "a: 1  ", "# yamllint enable", "b: 2"), outcome.Text);
    }

    /// <summary>
    ///     Validates that the directives apply to any rule that is run, fake rules included: a disabled finding gives neither a problem nor a fix.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_DisabledFindingOfFakeRule_GivesNoProblemAndNoFix()
    {
        // Arrange: a fake rule that would remove one space before a comment, which the directive in that comment disables
        const string text = "a: 1  # yamllint disable-line rule:fake\nb: 2  # note\n";
        var rules = Fakes(FakeFixableRule.Replacing("fake", "  #", " #"));

        // Act: fix
        var outcome = Fix(text, rules);

        // Assert: only the line without the directive is fixed, and no problem is left
        Assert.Multiple(
            () => Assert.Equal("a: 1  # yamllint disable-line rule:fake\nb: 2 # note\n", outcome.Text),
            () => Assert.Empty(outcome.Remaining),
            () => Assert.Single(outcome.Applied));
    }

    /// <summary>
    ///     Validates that the ignore patterns of a rule decide whether it fixes a file.
    /// </summary>
    /// <param name="ignorePath">The path that the patterns are matched against.</param>
    /// <param name="expectedFixed">Whether the file is fixed.</param>
    [Theory]
    [InlineData("generated/a.yaml", false)]
    [InlineData("generated/deep/a.yaml", false)]
    [InlineData("src/a.yaml", true)]
    [InlineData("a.yaml", true)]
    [InlineData(null, true)]
    public void DocumentFixer_Fix_RuleIgnorePattern_SkipsMatchingPaths(string? ignorePath, bool expectedFixed)
    {
        // Arrange: the trailing-spaces rule with an ignore pattern for the folder generated
        var settings = FixSupport.Only("trailing-spaces")
            .WithRule("trailing-spaces", RuleSettings.Enable() with { Ignore = IgnorePatternSet.Parse("generated/") });
        const string text = "a: 1  \n";

        // Act: fix with the path
        var outcome = Fix(text, Real(settings), ignorePath: ignorePath);

        // Assert: fixed unless the path is ignored; a file outside the root (null) is never ignored
        Assert.Multiple(
            () => Assert.Equal(expectedFixed ? "a: 1\n" : text, outcome.Text),
            () => Assert.Empty(outcome.Remaining));
    }

    /// <summary>
    ///     Validates that an ignored rule does not stop the other rules from fixing the file.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_OneRuleIgnored_OtherRulesStillFix()
    {
        // Arrange: two rules of which one ignores the file
        var settings = FixSupport.Only("trailing-spaces")
            .WithRule("colons", RuleSettings.Enable())
            .WithRule("trailing-spaces", RuleSettings.Enable() with { Ignore = IgnorePatternSet.Parse("a.yaml") });

        // Act: fix
        var outcome = Fix("a:   1  \n", Real(settings));

        // Assert: the colons are fixed and the trailing spaces are not
        Assert.Equal("a: 1  \n", outcome.Text);
    }

    /// <summary>
    ///     Validates that a canceled token stops the run with an operation canceled exception.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_CanceledToken_ThrowsOperationCanceledException()
    {
        // Arrange: a fixable document and a token that is already canceled
        using var source = new CancellationTokenSource();
        source.Cancel();

        // Act and assert: the run is canceled
        Assert.Throws<OperationCanceledException>(
            () => Fix("a: 1  \n", Real(FixSupport.Only("trailing-spaces")), cancellationToken: source.Token));
    }

    /// <summary>
    ///     Validates that a token that is canceled while the run is in progress stops it before the next pass.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_CanceledBetweenPasses_ThrowsOperationCanceledException()
    {
        // Arrange: a rule that cancels the token when it checks the text the second time
        using var source = new CancellationTokenSource();
        var checks = 0;
        var rule = Growing(() =>
        {
            checks++;
            if (checks == 2)
            {
                source.Cancel();
            }
        });

        // Act and assert: the run stops instead of making the second pass
        Assert.Throws<OperationCanceledException>(() => Fix("#\na: 1\n", Fakes(rule), cancellationToken: source.Token));
    }

    /// <summary>
    ///     Validates that the remaining problems are exactly the problems that a check of the fixed text reports.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_Remaining_EqualsLintOfFixedText()
    {
        // Arrange: a messy document and the default rules
        var text = "a:   1   \nb: [ 1,2 ]\r\n\r\n\r\n\r\n#bad comment\nc: yes\nlong: " + new string('x', 90) + "\n";
        var rules = Real(YamlLintSettings.Default);

        // Act: fix, and lint the result
        var outcome = Fix(text, rules);
        var linted = DocumentLinter.Lint(SourceDocument.Create(outcome.Text), "a.yaml", "a.yaml", rules);

        // Assert: the same problems with the same flags
        Assert.Multiple(
            () => Assert.NotEqual(text, outcome.Text),
            () => Assert.Equal(linted, outcome.Remaining));
    }

    /// <summary>
    ///     Validates that every optional or required argument is checked.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_NullArguments_ThrowArgumentNullException()
    {
        // Arrange: valid rules and options
        var rules = Real(FixSupport.Only("trailing-spaces"));

        // Act and assert: each null argument is rejected; a null ignore path is allowed
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => DocumentFixer.Fix(null!, "a: 1\n", null, rules, FixOptions.Default, CancellationToken.None)),
            () => Assert.Throws<ArgumentNullException>(() => DocumentFixer.Fix("a.yaml", null!, null, rules, FixOptions.Default, CancellationToken.None)),
            () => Assert.Throws<ArgumentNullException>(() => DocumentFixer.Fix("a.yaml", "a: 1\n", null, null!, FixOptions.Default, CancellationToken.None)),
            () => Assert.Throws<ArgumentNullException>(() => DocumentFixer.Fix("a.yaml", "a: 1\n", null, rules, null!, CancellationToken.None)),
            () => Assert.Empty(DocumentFixer.Fix("a.yaml", "a: 1\n", null, rules, FixOptions.Default, CancellationToken.None).Applied));
    }

    /// <summary>
    ///     Validates that a fix of the wrapping phase that would add a problem of another rule is refused with that rule
    ///     named, and the text stays as it was.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_WrappingFixThatAddsAProblem_IsRefusedWithTheRule()
    {
        // Arrange: a wrapping rule that writes a trailing space into a comment, with trailing-spaces enabled
        const string text = "a: 1 # zz\n";
        var rules = Real(FixSupport.Only("trailing-spaces"))
            .Append(FakeFixableRule.Configure(FakeFixableRule.Replacing("wrap", "zz", "yy ", FixPhase.Wrapping)))
            .ToList();

        // Act: fix
        var outcome = Fix(text, rules);

        // Assert: refused, with the rule that would have reported the new problem
        var refused = Assert.Single(outcome.Refused);
        Assert.Multiple(
            () => Assert.Equal(text, outcome.Text),
            () => Assert.Equal("wrap", refused.RuleId),
            () => Assert.Equal("the fix would add a problem (trailing-spaces)", refused.Reason));
    }

    /// <summary>
    ///     Validates that a fix of the wrapping phase that leaves its own problem is refused.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_WrappingFixThatLeavesItsProblem_IsRefused()
    {
        // Arrange: a wrapping rule whose fix writes the text that it reports again
        const string text = "a: 1 # zz\n";
        var rules = Fakes(FakeFixableRule.Replacing("wrap", "zz", "zzx", FixPhase.Wrapping));

        // Act: fix
        var outcome = Fix(text, rules);

        // Assert: refused, because the problem would stay
        var refused = Assert.Single(outcome.Refused);
        Assert.Multiple(
            () => Assert.Equal(text, outcome.Text),
            () => Assert.Equal("the fix would not remove the problem", refused.Reason));
    }

    /// <summary>
    ///     Validates that a fix of an earlier phase that adds a problem of a later phase is still applied, because the
    ///     later phase cleans up after it.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_LayoutFixThatAddsAProblem_IsStillApplied()
    {
        // Arrange: a layout rule that writes a trailing space into a comment, with trailing-spaces enabled
        const string text = "a: 1 # zz\n";
        var rules = Real(FixSupport.Only("trailing-spaces"))
            .Append(FakeFixableRule.Configure(FakeFixableRule.Replacing("layout", "zz", "yy ", FixPhase.Layout)))
            .ToList();

        // Act: fix
        var outcome = Fix(text, rules);

        // Assert: applied, and the trailing space was removed by the next pass
        Assert.Multiple(
            () => Assert.Equal("a: 1 # yy\n", outcome.Text),
            () => Assert.Empty(outcome.Refused),
            () => Assert.Empty(outcome.Remaining));
    }

    /// <summary>
    ///     Validates that a problem that its rule cannot fix and explains is listed with the refused fixes, with the
    ///     reason of the rule and the position in the fixed text.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_UnfixedReason_IsListedWithTheRefusedFixesAtTheFinalPosition()
    {
        // Arrange: a surplus blank line that empty-lines removes above a finding that another rule explains
        var settings = new YamlLintSettings().WithRule("empty-lines", RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Integer(1))));
        var rules = Real(settings)
            .Append(FakeFixableRule.Configure(FakeFixableRule.Reporting("explained", "q", "too hard")))
            .ToList();

        // Act: fix "a: 1", two blank lines, and "b: q"
        var outcome = Fix("a: 1\n\n\nb: q\n", rules);

        // Assert: the blank line is gone and the explained finding is listed at its line in the fixed text
        var refused = Assert.Single(outcome.Refused);
        Assert.Multiple(
            () => Assert.Equal("a: 1\n\nb: q\n", outcome.Text),
            () => Assert.Equal(("explained", 3, 4, "too hard"), (refused.RuleId, refused.Line, refused.Column, refused.Reason)));
    }

    /// <summary>
    ///     Creates a rule that, while the text is the given one, has one fix with a fallback.
    /// </summary>
    /// <param name="id">The rule identifier.</param>
    /// <param name="from">The text that the rule fixes.</param>
    /// <param name="edit">The edit of the fix.</param>
    /// <param name="fallback">The edit of the fallback.</param>
    /// <returns>The rule.</returns>
    private static FakeFixableRule FallingBack(string id, string from, TextEdit edit, TextEdit fallback) =>
        new(
            id,
            FixPhase.Layout,
            DataRelaxation.None,
            (document, _) => document.Text == from
                ? [RuleFix.Of(new RuleFinding(1, 1, id + " found"), edit) with { Fallback = [fallback] }]
                : []);

    /// <summary>
    ///     Validates that a refused fix that has a fallback gets the fallback in its place, which is applied when it
    ///     keeps the data.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_RefusedFixWithFallback_AppliesTheFallback()
    {
        // Arrange: a fix that changes the value 1 to 2, with a fallback that only widens the space after the colon
        const string text = "a: 1\n";
        var rules = Fakes(FallingBack("fallback", text, TextEdit.Replace(3, 4, "2"), TextEdit.Replace(1, 3, ":  ")));

        // Act: fix
        var outcome = Fix(text, rules);

        // Assert: the fallback was applied, and nothing was refused
        var applied = Assert.Single(outcome.Applied);
        Assert.Multiple(
            () => Assert.Equal("a:  1\n", outcome.Text),
            () => Assert.Equal("fallback", applied.RuleId),
            () => Assert.Empty(outcome.Refused));
    }

    /// <summary>
    ///     Validates that a fallback that fails the check too is refused, with its own reason, and that the text stays.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_FallbackThatIsRefusedToo_IsRefusedWithItsReason()
    {
        // Arrange: a fix that changes the value 1 to 2, with a fallback that changes it to 3
        const string text = "a: 1\n";
        var rules = Fakes(FallingBack("fallback", text, TextEdit.Replace(3, 4, "2"), TextEdit.Replace(3, 4, "3")));

        // Act: fix
        var outcome = Fix(text, rules);

        // Assert: unchanged, with one refusal that says the data would change
        var refused = Assert.Single(outcome.Refused);
        Assert.Multiple(
            () => Assert.Equal(text, outcome.Text),
            () => Assert.Empty(outcome.Applied),
            () => Assert.Equal("fallback", refused.RuleId),
            () => Assert.Equal("the fix would change the data that the file loads to", refused.Reason));
    }

    /// <summary>
    ///     Validates that the fallback of a refused fix is not tried when it overlaps another fix of the pass, so that
    ///     the other fix is applied and the refused fix stays refused.
    /// </summary>
    [Fact]
    public void DocumentFixer_Fix_FallbackOverlappingAnotherFix_IsNotTried()
    {
        // Arrange: a fix that changes the value 1, with a fallback inside the text that another rule widens
        const string text = "a: 1\nb: 2\n";
        var rules = Fakes(
            FallingBack("fallback", text, TextEdit.Replace(3, 4, "9"), TextEdit.Replace(6, 8, ":  ")),
            ReplacingFirst("other", "b: 2", "b:  2", DataRelaxation.None));

        // Act: fix
        var outcome = Fix(text, rules);

        // Assert: only the other fix was applied; the fallback would have conflicted with it
        Assert.Multiple(
            () => Assert.Equal("a: 1\nb:  2\n", outcome.Text),
            () => Assert.Equal(["other"], outcome.Applied.Select(applied => applied.RuleId)));
    }
}
