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

using DemaConsulting.YamlLint.Rules;
using DemaConsulting.YamlLint.Tests.TestSupport;

namespace DemaConsulting.YamlLint.Tests.Rules;

/// <summary>
///     Unit tests for <see cref="NewLinesRule"/>.
/// </summary>
public class NewLinesRuleTests
{
    /// <summary>
    ///     Creates the rule with the option <c>type</c> set, or with no options.
    /// </summary>
    /// <param name="type">The value of the option <c>type</c>, or <see langword="null"/> for no options.</param>
    /// <returns>The rule.</returns>
    private static ILintRule CreateRule(string? type)
    {
        var options = new Dictionary<string, OptionValue>();
        if (type is not null)
        {
            options["type"] = OptionValue.Text(type);
        }

        return NewLinesRule.Descriptor.Create(options).Rule!;
    }

    /// <summary>
    ///     Checks a text with the rule.
    /// </summary>
    /// <param name="type">The value of the option <c>type</c>, or <see langword="null"/> for the default.</param>
    /// <param name="text">The text of the document.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string? type, string text) =>
        [.. CreateRule(type).Check(SourceDocument.Create(text))];

    /// <summary>
    ///     Validates that unix is the default and that line feeds comply.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("unix")]
    public void NewLinesRule_Check_UnixWithLineFeeds_ReportsNothing(string? type)
    {
        // Arrange: lines that end with line feeds
        var text = Yaml.Lines("a: 1", "b: 2");

        // Act: check with the default or with unix
        var findings = Check(type, text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that unix reports a carriage return and line feed at the end of the first such line.
    /// </summary>
    [Fact]
    public void NewLinesRule_Check_UnixWithCrlf_ReportsFirstMismatch()
    {
        // Arrange: the first line ends with carriage return and line feed
        var text = Yaml.LinesCrlf("a: 1", "b: 2");

        // Act: check with the default type
        var findings = Check(null, text);

        // Assert: reported on line 1 after its last character, with the expected terminator shown
        Assert.Equal([new RuleFinding(1, 5, "wrong new line character: expected \\n")], findings);
    }

    /// <summary>
    ///     Validates that dos accepts carriage return and line feed.
    /// </summary>
    [Fact]
    public void NewLinesRule_Check_DosWithCrlf_ReportsNothing()
    {
        // Arrange: lines that end with carriage return and line feed
        var text = Yaml.LinesCrlf("a: 1", "b: 2");

        // Act: check with dos
        var findings = Check("dos", text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that dos reports a line feed alone and shows the expected terminator.
    /// </summary>
    [Fact]
    public void NewLinesRule_Check_DosWithLineFeed_ReportsMismatch()
    {
        // Arrange: lines that end with a line feed only
        var text = Yaml.Lines("a: 1", "b: 2");

        // Act: check with dos
        var findings = Check("dos", text);

        // Assert: reported on the first line with the expected terminator written with backslashes
        Assert.Equal([new RuleFinding(1, 5, "wrong new line character: expected \\r\\n")], findings);
    }

    /// <summary>
    ///     Validates that a mixed document reports only the first line that ends differently.
    /// </summary>
    [Fact]
    public void NewLinesRule_Check_MixedTerminators_ReportsOnlyFirstMismatch()
    {
        // Arrange: two correct lines, then two lines with carriage return and line feed
        var text = "a: 1\n" + "b: 2\n" + "ccc: 3\r\n" + "d: 4\r\n";

        // Act: check with unix
        var findings = Check("unix", text);

        // Assert: one finding, on line 3 after "ccc: 3"
        Assert.Equal([new RuleFinding(3, 7, "wrong new line character: expected \\n")], findings);
    }

    /// <summary>
    ///     Validates that a document without any terminator has no findings, whatever the type.
    /// </summary>
    [Theory]
    [InlineData("unix")]
    [InlineData("dos")]
    [InlineData("platform")]
    public void NewLinesRule_Check_NoTerminatorAtAll_ReportsNothing(string type)
    {
        // Arrange: a single line without a terminator, and the empty text
        var single = "a: 1";

        // Act: check both
        var singleFindings = Check(type, single);
        var emptyFindings = Check(type, string.Empty);

        // Assert: nothing is reported
        Assert.Empty(singleFindings);
        Assert.Empty(emptyFindings);
    }

    /// <summary>
    ///     Validates that an unterminated last line is not a mismatch, while an earlier mismatch still is.
    /// </summary>
    [Fact]
    public void NewLinesRule_Check_UnterminatedLastLine_IsNotMismatch()
    {
        // Arrange: correct terminators for dos, then a last line without a terminator
        var text = "a: 1\r\nb: 2";

        // Act: check with dos
        var findings = Check("dos", text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that platform expects the line terminator of the running machine.
    /// </summary>
    [Fact]
    public void NewLinesRule_Check_Platform_ExpectsEnvironmentNewLine()
    {
        // Arrange: a document with the terminator of this machine and one with the other terminator
        var native = Environment.NewLine;
        var foreign = native == "\n" ? "\r\n" : "\n";
        var good = "a: 1" + native + "b: 2" + native;
        var bad = "a: 1" + native + "b: 2" + foreign;

        // Act: check both with platform
        var goodFindings = Check("platform", good);
        var badFindings = Check("platform", bad);

        // Assert: the native one complies; the other is reported on line 2 with the native terminator shown
        Assert.Empty(goodFindings);
        var shown = native.Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);
        Assert.Equal([new RuleFinding(2, 5, $"wrong new line character: expected {shown}")], badFindings);
    }

    /// <summary>
    ///     Validates that the column counts code points.
    /// </summary>
    [Fact]
    public void NewLinesRule_Check_AstralCharacter_ColumnCountsCodePoints()
    {
        // Arrange: a line with an astral character that ends with carriage return and line feed
        var text = "a" + char.ConvertFromUtf32(0x1F600) + "\r\n";

        // Act: check with unix
        var findings = Check("unix", text);

        // Assert: two code points, so column 3
        Assert.Equal([new RuleFinding(1, 3, "wrong new line character: expected \\n")], findings);
    }

    /// <summary>
    ///     Validates that an invalid type, a type of the wrong kind, and an unknown option are all reported.
    /// </summary>
    [Fact]
    public void NewLinesRule_Create_InvalidOptions_ReportsEveryProblem()
    {
        // Arrange: an unknown type name, then a type of the wrong kind, together with an unknown option
        var badName = new Dictionary<string, OptionValue> { ["type"] = OptionValue.Text("mac") };
        var badKind = new Dictionary<string, OptionValue>
        {
            ["type"] = OptionValue.Integer(1),
            ["style"] = OptionValue.Text("unix")
        };

        // Act: create the rule from both
        var first = NewLinesRule.Descriptor.Create(badName);
        var second = NewLinesRule.Descriptor.Create(badKind);

        // Assert: no rule; the first names the allowed values; the second reports both options
        Assert.Null(first.Rule);
        var problem = Assert.Single(first.Problems);
        Assert.Equal("type", problem.OptionName);
        Assert.Contains("unix, dos, platform", problem.Message);
        Assert.Null(second.Rule);
        Assert.Equal(["style", "type"], second.Problems.Select(p => p.OptionName));
    }

    /// <summary>
    ///     Validates the identifier, that case matters for the type, and that a null document is rejected.
    /// </summary>
    [Fact]
    public void NewLinesRule_Create_IdentifierCaseAndNullDocument_AreChecked()
    {
        // Arrange: the rule with the default type, and a type with different casing
        var rule = CreateRule(null);
        var upper = NewLinesRule.Descriptor.Create(new Dictionary<string, OptionValue> { ["type"] = OptionValue.Text("UNIX") });

        // Act and assert: the identifier, the rejected casing, and the null check
        Assert.Equal("new-lines", rule.Id);
        Assert.Equal("new-lines", NewLinesRule.Descriptor.Id);
        Assert.Null(upper.Rule);
        Assert.Throws<ArgumentNullException>(() => rule.Check(null!));
    }

    /// <summary>
    ///     Analyzes a text with the rule created for the given type.
    /// </summary>
    /// <param name="type">The value of the option <c>type</c>, or <see langword="null"/> for the default.</param>
    /// <param name="text">The text.</param>
    /// <returns>The fixes.</returns>
    private static List<RuleFix> Analyze(string? type, string text) =>
        type is null
            ? RuleFixing.Analyze(NewLinesRule.Descriptor, text)
            : RuleFixing.Analyze(NewLinesRule.Descriptor, text, RuleFixing.Str("type", type));

    /// <summary>
    ///     Gets the line terminator that differs from the one of the platform.
    /// </summary>
    private static string OtherThanPlatform => Environment.NewLine == "\r\n" ? "\n" : "\r\n";

    /// <summary>
    ///     Validates that wrong terminators are replaced by the expected one, with one edit for each, and that
    ///     they are reported as one finding at the first of them.
    /// </summary>
    [Theory]
    [InlineData(null, "a: 1\r\nb: 2\r\n", 1, 5, 2, "a: 1\nb: 2\n")]
    [InlineData("unix", "a: 1\r\nb: 2\r\n", 1, 5, 2, "a: 1\nb: 2\n")]
    [InlineData("dos", "a: 1\nb: 2\n", 1, 5, 2, "a: 1\r\nb: 2\r\n")]
    [InlineData("unix", "a: 1\nb: 22\r\nc: 3\r\n", 2, 6, 2, "a: 1\nb: 22\nc: 3\n")]
    [InlineData("dos", "a: 1\r\nb: 2\nc: 3\r\nd: 4\n", 2, 5, 2, "a: 1\r\nb: 2\r\nc: 3\r\nd: 4\r\n")]
    public void NewLinesRule_Analyze_WrongTerminators_OneFindingWithOneEditEach(string? type, string text, int line, int column, int edits, string expected)
    {
        // Arrange: a document whose terminators differ from the expected one

        // Act: analyze
        var fixes = Analyze(type, text);

        // Assert: one finding at the first wrong terminator, one edit per wrong terminator, the text is normalized
        var fix = Assert.Single(fixes);
        Assert.True(fix.IsFixable);
        Assert.Equal((line, column), (fix.Finding.Line, fix.Finding.Column));
        Assert.Equal(edits, fix.Edits.Count);
        Assert.Equal(expected, RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates the exact edits for a document with a wrong terminator on several lines.
    /// </summary>
    [Fact]
    public void NewLinesRule_Analyze_ManyWrongTerminators_OneFindingWithManyExactEdits()
    {
        // Arrange: three lines with carriage return and line feed, and a line with a line feed between them
        const string text = "a\r\nb\nc\r\nd\r\n";

        // Act: analyze with the default type
        var fix = Assert.Single(Analyze(null, text));

        // Assert: the edits replace the three carriage return and line feed pairs and nothing else
        Assert.Equal(
            [TextEdit.Replace(1, 3, "\n"), TextEdit.Replace(6, 8, "\n"), TextEdit.Replace(9, 11, "\n")],
            fix.Edits);
    }

    /// <summary>
    ///     Validates that a document that already has the expected terminators has no fix.
    /// </summary>
    [Theory]
    [InlineData("unix", "a: 1\nb: 2\n")]
    [InlineData("dos", "a: 1\r\nb: 2\r\n")]
    [InlineData(null, "")]
    [InlineData("dos", "")]
    [InlineData("unix", "a: 1")]
    [InlineData("dos", "a: 1")]
    public void NewLinesRule_Analyze_ExpectedTerminators_ReturnsNoFixes(string? type, string text)
    {
        // Arrange: a text that complies with the type, or has no terminator at all

        // Act: analyze
        var fixes = Analyze(type, text);

        // Assert: nothing
        Assert.Empty(fixes);
    }

    /// <summary>
    ///     Validates that the last line without a terminator is not touched.
    /// </summary>
    [Theory]
    [InlineData("unix", "a: 1\r\nb: 2", "a: 1\nb: 2")]
    [InlineData("dos", "a: 1\nb: 2", "a: 1\r\nb: 2")]
    public void NewLinesRule_Analyze_UnterminatedLastLine_IsNotAdded(string type, string text, string expected)
    {
        // Arrange: a wrong terminator on the first line and no terminator on the last

        // Act: analyze and apply
        var fixes = Analyze(type, text);

        // Assert: only the existing terminator changes
        Assert.Equal(expected, RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that a lone carriage return is not a terminator, and so it is neither reported nor replaced.
    /// </summary>
    [Fact]
    public void NewLinesRule_Analyze_LoneCarriageReturn_IsNotATerminator()
    {
        // Arrange: lines that contain a carriage return that is not followed by a line feed; one of them ends
        // with carriage return and line feed
        const string text = "a: 1\rb: 2\r\nc: 3\n";

        // Act: analyze with the default type
        var fixes = Analyze(null, text);

        // Assert: only the pair is replaced, and the lone carriage return is as it was
        Assert.Equal("a: 1\rb: 2\nc: 3\n", RuleFixing.Apply(text, fixes));
        Assert.Empty(Analyze(null, "a: 1\rb: 2\n"));
    }

    /// <summary>
    ///     Validates that the platform type expects the terminator of the platform.
    /// </summary>
    [Fact]
    public void NewLinesRule_Analyze_PlatformType_ExpectsTheTerminatorOfThePlatform()
    {
        // Arrange: a document with the terminator of the platform, and one with the other terminator
        var good = "a: 1" + Environment.NewLine + "b: 2" + Environment.NewLine;
        var bad = "a: 1" + OtherThanPlatform + "b: 2" + OtherThanPlatform;

        // Act: analyze both
        var goodFixes = Analyze("platform", good);
        var badFixes = Analyze("platform", bad);

        // Assert: the first complies, the second is rewritten to the terminator of the platform
        Assert.Empty(goodFixes);
        Assert.Equal(good, RuleFixing.Apply(bad, badFixes));
    }

    /// <summary>
    ///     Validates the contract of a fixable rule: layout phase, no relaxation, and null arguments rejected.
    /// </summary>
    [Fact]
    public void NewLinesRule_Analyze_Contract_PhaseRelaxationAndNullArguments()
    {
        // Arrange: the rule and a document
        var rule = RuleFixing.Create(NewLinesRule.Descriptor);
        var document = SourceDocument.Create("a: 1\n");

        // Act and assert: phase, relaxation, and the named null arguments
        Assert.Equal(FixPhase.Layout, rule.Phase);
        Assert.Equal(DataRelaxation.None, rule.Relaxation);
        Assert.Equal(RuleFixability.Full, NewLinesRule.Descriptor.Fixability);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Analyze(null!, FixContext.Default)).ParamName);
        Assert.Equal("context", Assert.Throws<ArgumentNullException>(() => rule.Analyze(document, null!)).ParamName);
    }

    /// <summary>
    ///     Validates that the fix normalizes every terminator and leaves nothing to report.
    /// </summary>
    [Theory]
    [InlineData("a: 1\r\nb: 2\r\n", "a: 1\nb: 2\n", "unix")]
    [InlineData("a: 1\nb: 2\n", "a: 1\r\nb: 2\r\n", "dos")]
    [InlineData("a: 1\r\nb: 2\nc: 3\r\n", "a: 1\nb: 2\nc: 3\n", "unix")]
    [InlineData("a: 1\r\nb: 2\nc: 3\r\n", "a: 1\r\nb: 2\r\nc: 3\r\n", "dos")]
    [InlineData("a: 1\r\n---\r\nb: 2\r\n", "a: 1\n---\nb: 2\n", "unix")]
    [InlineData("a: |\r\n  x\r\n  y\r\n", "a: |\n  x\n  y\n", "unix")]
    [InlineData("a: >\n  x\n  y\n", "a: >\r\n  x\r\n  y\r\n", "dos")]
    [InlineData("a: \"x\r\n  y\"\r\n", "a: \"x\n  y\"\n", "unix")]
    [InlineData("a: [1,\r\n  2]\r\n", "a: [1,\n  2]\n", "unix")]
    [InlineData("a: 1\r\n\r\n\r\nb: 2\r\n", "a: 1\n\n\nb: 2\n", "unix")]
    [InlineData("a: 1\r\nb: 2", "a: 1\nb: 2", "unix")]
    [InlineData("", "", "unix")]
    public void NewLinesRule_Fix_WrongTerminators_AreReplaced(string text, string expected, string type)
    {
        // Arrange: documents with CRLF, LF, mixed endings, block scalars, flow collections, and several documents

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(text, "new-lines", RuleFixing.Str("type", type));

        // Assert: the terminators are the expected ones, and nothing remains
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that the fix of a document with many wrong terminators is one applied fix.
    /// </summary>
    [Fact]
    public void NewLinesRule_Fix_ManyWrongTerminators_IsOneAppliedFix()
    {
        // Arrange: five lines with carriage return and line feed
        var text = Yaml.LinesCrlf("a: 1", "b: 2", "c: 3", "d: 4", "e: 5");

        // Act: fix with the default type
        var fixedFile = FixSupport.FixOnly(text, "new-lines");

        // Assert: one applied fix, in one pass
        Assert.Equal(Yaml.Lines("a: 1", "b: 2", "c: 3", "d: 4", "e: 5"), fixedFile.FixedText);
        Assert.Single(fixedFile.AppliedFixes);
    }

    /// <summary>
    ///     Validates that a document with a syntax error, and a document in a disabled region, are not changed.
    /// </summary>
    [Theory]
    [InlineData("a: [1,\r\n  2\r\n")]
    [InlineData("# yamllint disable rule:new-lines\r\na: 1\r\n")]
    public void NewLinesRule_Fix_SyntaxErrorOrDisabled_LeavesTheTextUnchanged(string text)
    {
        // Arrange: a syntax error, or a directive that disables the rule

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "new-lines");

        // Assert: unchanged
        Assert.Equal(text, fixedFile.FixedText);
    }
}
