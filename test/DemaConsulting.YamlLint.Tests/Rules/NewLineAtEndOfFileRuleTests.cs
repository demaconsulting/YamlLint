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
///     Unit tests for <see cref="NewLineAtEndOfFileRule"/>.
/// </summary>
public class NewLineAtEndOfFileRuleTests
{
    /// <summary>
    ///     The message that the rule reports.
    /// </summary>
    private const string Message = "no new line character at the end of file";

    /// <summary>
    ///     Creates the rule with no options.
    /// </summary>
    /// <returns>The rule.</returns>
    private static ILintRule CreateRule() =>
        NewLineAtEndOfFileRule.Descriptor.Create(new Dictionary<string, OptionValue>()).Rule!;

    /// <summary>
    ///     Checks a text with the rule.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string text) => [.. CreateRule().Check(SourceDocument.Create(text))];

    /// <summary>
    ///     Validates that a document that ends with a line feed has no findings.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Check_EndsWithLineFeed_ReportsNothing()
    {
        // Arrange: lines that all end with a line feed
        var text = Yaml.Lines("a: 1", "b: 2");

        // Act: check the document
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a document that ends with a carriage return and a line feed has no findings.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Check_EndsWithCrlf_ReportsNothing()
    {
        // Arrange: lines that all end with carriage return and line feed
        var text = Yaml.LinesCrlf("a: 1", "b: 2");

        // Act: check the document
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a missing final line feed is reported on the last line after its last character.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Check_MissingFinalNewline_ReportsLastLineAfterLastCharacter()
    {
        // Arrange: three lines, the last one without a terminator
        var text = Yaml.LinesWithoutFinalNewline("a: 1", "b: 2", "c: 3");

        // Act: check the document
        var findings = Check(text);

        // Assert: one finding on line 3 at column 5, just after "c: 3"
        Assert.Equal([new RuleFinding(3, 5, Message)], findings);
    }

    /// <summary>
    ///     Validates that the empty text has no findings.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Check_EmptyText_ReportsNothing()
    {
        // Arrange: the empty text

        // Act: check the document
        var findings = Check(string.Empty);

        // Assert: an empty file needs no final line feed
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a last line of only spaces without a terminator is still reported.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Check_WhitespaceOnlyLastLine_IsReported()
    {
        // Arrange: a first line and a last line of three spaces without a terminator
        var text = Yaml.LinesWithoutFinalNewline("a: 1", Yaml.Spaces(3));

        // Act: check the document
        var findings = Check(text);

        // Assert: reported at the column after the spaces
        Assert.Equal([new RuleFinding(2, 4, Message)], findings);
    }

    /// <summary>
    ///     Validates that a text that is a single line without a terminator is reported.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Check_SingleLineWithoutTerminator_IsReported()
    {
        // Arrange: one line with no terminator
        const string text = "a";

        // Act: check the document
        var findings = Check(text);

        // Assert: reported on line 1 after the character
        Assert.Equal([new RuleFinding(1, 2, Message)], findings);
    }

    /// <summary>
    ///     Validates that a final carriage return alone is not a terminator, and that the column counts code
    ///     points.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Check_LoneCarriageReturnAndAstralCharacter_ColumnCountsCodePoints()
    {
        // Arrange: a last line with an astral character and a carriage return but no line feed
        var text = "a: " + char.ConvertFromUtf32(0x1F600) + "\r";

        // Act: check the document
        var findings = Check(text);

        // Assert: four code points ("a", ":", " ", and the astral character) plus the carriage return, so column 6
        Assert.Equal([new RuleFinding(1, 6, Message)], findings);
    }

    /// <summary>
    ///     Validates that the rule has its identifier and accepts no options.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Create_Options_AcceptsNoneAndRejectsAny()
    {
        // Arrange: no options, and an option that the rule does not have
        var none = new Dictionary<string, OptionValue>();
        var unknown = new Dictionary<string, OptionValue> { ["type"] = OptionValue.Text("unix") };

        // Act: create the rule both ways
        var created = NewLineAtEndOfFileRule.Descriptor.Create(none);
        var rejected = NewLineAtEndOfFileRule.Descriptor.Create(unknown);

        // Assert: the first creates the rule, the second reports the option
        Assert.Equal("new-line-at-end-of-file", created.Rule?.Id);
        Assert.Null(rejected.Rule);
        Assert.Equal("type", Assert.Single(rejected.Problems).OptionName);
    }

    /// <summary>
    ///     Validates that the rule rejects a null document.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: the rule created with no options
        var rule = NewLineAtEndOfFileRule.Descriptor.Create(new Dictionary<string, OptionValue>()).Rule!;

        // Act and assert: a null document is rejected, naming the parameter
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Check(null!)).ParamName);
    }

    /// <summary>
    ///     Analyzes a text with the rule and the given fix context.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="context">The fix context, or <see langword="null"/> for the one that fits the document.</param>
    /// <returns>The fixes.</returns>
    private static List<RuleFix> Analyze(string text, FixContext? context = null) =>
        RuleFixing.Analyze(NewLineAtEndOfFileRule.Descriptor, text, context ?? FixContext.For(SourceDocument.Create(text)));

    /// <summary>
    ///     Validates that the fix appends the line terminator of the context at the end of the text.
    /// </summary>
    [Theory]
    [InlineData("a: 1", "\n", "a: 1\n")]
    [InlineData("a: 1", "\r\n", "a: 1\r\n")]
    [InlineData("a: 1\nb: 2", "\n", "a: 1\nb: 2\n")]
    [InlineData("a: 1\r\nb: 2", "\r\n", "a: 1\r\nb: 2\r\n")]
    [InlineData("a: 1\r\nb: 2", "\n", "a: 1\r\nb: 2\n")]
    [InlineData("   ", "\n", "   \n")]
    [InlineData("# comment", "\n", "# comment\n")]
    [InlineData("a: \U0001F600", "\n", "a: \U0001F600\n")]
    public void NewLineAtEndOfFileRule_Analyze_MissingFinalTerminator_AppendsTheContextTerminator(string text, string newLine, string expected)
    {
        // Arrange: a document whose last line has no terminator

        // Act: analyze with a context that writes the given terminator
        var fixes = Analyze(text, new FixContext(newLine));

        // Assert: one fixable finding, whose only edit is the insertion at the end of the text
        var fix = Assert.Single(fixes);
        Assert.True(fix.IsFixable);
        Assert.Equal([TextEdit.Insert(text.Length, newLine)], fix.Edits);
        Assert.Equal(expected, RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that the context made for the document writes the terminator that the document uses.
    /// </summary>
    [Theory]
    [InlineData("a: 1\nb: 2", "\n")]
    [InlineData("a: 1\r\nb: 2", "\r\n")]
    [InlineData("a: 1", "\n")]
    public void NewLineAtEndOfFileRule_Analyze_ContextOfDocument_UsesTheDocumentsTerminator(string text, string newLine)
    {
        // Arrange: a document with no final terminator

        // Act: analyze with the context that is made for the document
        var fix = Assert.Single(Analyze(text));

        // Assert: the terminator of the document is appended
        Assert.Equal([TextEdit.Insert(text.Length, newLine)], fix.Edits);
    }

    /// <summary>
    ///     Validates that a document that ends with a terminator, and the empty document, have no fix.
    /// </summary>
    [Theory]
    [InlineData("a: 1\n")]
    [InlineData("a: 1\r\n")]
    [InlineData("\n")]
    [InlineData("")]
    [InlineData("a: 1\n\n\n")]
    public void NewLineAtEndOfFileRule_Analyze_FinalTerminatorPresent_ReturnsNoFixes(string text)
    {
        // Arrange: a text that ends with a terminator, or is empty

        // Act: analyze
        var fixes = Analyze(text);

        // Assert: nothing
        Assert.Empty(fixes);
    }

    /// <summary>
    ///     Validates the contract of a fixable rule: layout phase, no relaxation, and null arguments rejected.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Analyze_Contract_PhaseRelaxationAndNullArguments()
    {
        // Arrange: the rule and a document
        var rule = RuleFixing.Create(NewLineAtEndOfFileRule.Descriptor);
        var document = SourceDocument.Create("a: 1\n");

        // Act and assert: phase, relaxation, and the named null arguments
        Assert.Equal(FixPhase.Layout, rule.Phase);
        Assert.Equal(DataRelaxation.None, rule.Relaxation);
        Assert.Equal(RuleFixability.Partial, NewLineAtEndOfFileRule.Descriptor.Fixability);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Analyze(null!, FixContext.Default)).ParamName);
        Assert.Equal("context", Assert.Throws<ArgumentNullException>(() => rule.Analyze(document, null!)).ParamName);
    }

    /// <summary>
    ///     Validates that the fix adds the terminator and leaves nothing to report.
    /// </summary>
    [Theory]
    [InlineData("a: 1", "a: 1\n")]
    [InlineData("a: 1\r\nb: 2", "a: 1\r\nb: 2\r\n")]
    [InlineData("a: 1\n---\nb: 2", "a: 1\n---\nb: 2\n")]
    [InlineData("a: [1, 2]", "a: [1, 2]\n")]
    [InlineData("a: 1 # note", "a: 1 # note\n")]
    [InlineData("a: 'x\n  y'", "a: 'x\n  y'\n")]
    [InlineData("- a\n- b", "- a\n- b\n")]
    [InlineData("a: 1\n", "a: 1\n")]
    [InlineData("", "")]
    public void NewLineAtEndOfFileRule_Fix_MissingFinalTerminator_IsAppended(string text, string expected)
    {
        // Arrange: a document in block, flow, multi-document, and CRLF forms

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(text, "new-line-at-end-of-file");

        // Assert: the terminator of the document is at the end, and nothing remains
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that a block scalar that ends the document and whose value would change with a final line
    ///     terminator is not changed: the finding is refused and reported with the reason, and the block keeps its style.
    /// </summary>
    [Theory]
    [InlineData("a: |\n  x")]
    [InlineData("a: >\n  x")]
    [InlineData("a: |+\n  x")]
    [InlineData("a: >+\n  x")]
    [InlineData("a: |\n  x\n  y")]
    [InlineData("a: |\r\n  x")]
    public void NewLineAtEndOfFileRule_Fix_BlockScalarAtEndOfText_IsRefusedAndReported(string text)
    {
        // Arrange: a block scalar whose last line has no terminator, so that its value has no final line break

        // Act: fix with only this rule enabled; the shared checks verify that the loaded data is the same
        var fixedFile = FixSupport.FixOnly(text, "new-line-at-end-of-file");

        // Assert: the text is as it was, and the finding is refused with the reason and remains
        Assert.Equal(text, fixedFile.FixedText);
        var refused = Assert.Single(fixedFile.RefusedFixes);
        Assert.Equal(("new-line-at-end-of-file", ScalarTextFixer.ReasonFinalBreak), (refused.RuleId, refused.Reason));
        Assert.Single(fixedFile.RemainingProblems);
        Assert.Empty(fixedFile.AppliedFixes);
    }

    /// <summary>
    ///     Validates the rule level result for a block scalar that ends the document: no edits and the reason.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Analyze_BlockScalarAtEndOfText_HasNoFixAndAReason()
    {
        // Arrange: a literal scalar that ends the document without a terminator
        const string text = "a: |\n  x";

        // Act: analyze
        var fix = Assert.Single(RuleFixing.Analyze(NewLineAtEndOfFileRule.Descriptor, text));

        // Assert: nothing to apply and the reason of the refusal
        Assert.False(fix.IsFixable);
        Assert.Equal(ScalarTextFixer.ReasonFinalBreak, fix.Reason);
    }

    /// <summary>
    ///     Validates that a block scalar whose value does not end with a line break keeps its form, because the
    ///     terminator does not change it.
    /// </summary>
    [Theory]
    [InlineData("a: |-\n  x", "a: |-\n  x\n")]
    [InlineData("a: >-\n  x", "a: >-\n  x\n")]
    public void NewLineAtEndOfFileRule_Fix_StrippedBlockScalarAtEndOfText_KeepsItsForm(string text, string expected)
    {
        // Arrange: a stripped scalar whose last line has no terminator

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(text, "new-line-at-end-of-file");

        // Assert: only the terminator is added
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RefusedFixes);
    }

    /// <summary>
    ///     Validates that a scalar that spans lines and ends the document keeps its form when the terminator does not
    ///     change its value.
    /// </summary>
    [Theory]
    [InlineData("a: x\n  y", "a: x\n  y\n")]
    [InlineData("a: \"x\n  y\"", "a: \"x\n  y\"\n")]
    public void NewLineAtEndOfFileRule_Fix_MultiLineScalarAtEndOfText_KeepsItsForm(string text, string expected)
    {
        // Arrange: a plain or quoted scalar over two lines, without a final terminator

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(text, "new-line-at-end-of-file");

        // Assert: only the terminator is added
        Assert.Equal(expected, fixedFile.FixedText);
    }

    /// <summary>
    ///     Validates that a rule that is disabled by a directive is not fixed.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Fix_DisabledByDirective_LeavesTheTextUnchanged()
    {
        // Arrange: a document without a final terminator, in a region where the rule is disabled
        var text = Yaml.LinesWithoutFinalNewline("# yamllint disable rule:new-line-at-end-of-file", "a: 1");

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "new-line-at-end-of-file");

        // Assert: unchanged
        Assert.Equal(text, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that a document with a syntax error is not changed.
    /// </summary>
    [Fact]
    public void NewLineAtEndOfFileRule_Fix_SyntaxError_LeavesTheTextUnchanged()
    {
        // Arrange: an unclosed flow sequence without a final terminator
        const string text = "a: [1, 2";

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "new-line-at-end-of-file");

        // Assert: unchanged
        Assert.Equal(text, fixedFile.FixedText);
    }
}
