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
///     Unit tests for <see cref="TrailingSpacesRule"/>.
/// </summary>
/// <remarks>
///     The documents are built with the <see cref="Yaml"/> helper so that trailing spaces, tabs, and carriage
///     returns are explicit in the test code.
/// </remarks>
public class TrailingSpacesRuleTests
{
    /// <summary>
    ///     Creates the rule with no options.
    /// </summary>
    /// <returns>The rule.</returns>
    private static ILintRule CreateRule() =>
        TrailingSpacesRule.Descriptor.Create(new Dictionary<string, OptionValue>()).Rule!;

    /// <summary>
    ///     Checks a text with the rule.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string text) => [.. CreateRule().Check(SourceDocument.Create(text))];

    /// <summary>
    ///     Validates that a document without trailing whitespace has no findings.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Check_NoTrailingSpaces_ReportsNothing()
    {
        // Arrange: lines that end with text, one empty line, and one with inner spaces
        var text = Yaml.Lines("key: value", string.Empty, "a b: c d");

        // Act: check the document
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates the line and column of one trailing space.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Check_TrailingSpace_ReportsColumnOfFirstTrailingCharacter()
    {
        // Arrange: the second line ends with one space after "b: 2"
        var text = Yaml.Lines("a: 1", "b: 2" + Yaml.Spaces(1), "c: 3");

        // Act: check the document
        var findings = Check(text);

        // Assert: one finding on line 2 at column 5, the position of the space
        Assert.Equal([new RuleFinding(2, 5, "trailing spaces")], findings);
    }

    /// <summary>
    ///     Validates that a trailing tab is reported like a space.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Check_TrailingTab_IsReported()
    {
        // Arrange: a line that ends with a tab
        var text = Yaml.Lines("a: 1\t");

        // Act: check the document
        var findings = Check(text);

        // Assert: reported at the tab
        Assert.Equal([new RuleFinding(1, 5, "trailing spaces")], findings);
    }

    /// <summary>
    ///     Validates that a run of mixed spaces and tabs is one finding at the start of the run.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Check_MixedRun_ReportsOnceAtStartOfRun()
    {
        // Arrange: a value followed by a space, a tab, and two spaces
        var text = Yaml.Lines("key: v \t  ");

        // Act: check the document
        var findings = Check(text);

        // Assert: a single finding at the first whitespace character
        Assert.Equal([new RuleFinding(1, 7, "trailing spaces")], findings);
    }

    /// <summary>
    ///     Validates that a line of only whitespace is reported from column 1.
    /// </summary>
    [Theory]
    [InlineData(" ")]
    [InlineData("    ")]
    [InlineData("\t")]
    [InlineData(" \t ")]
    public void TrailingSpacesRule_Check_WhitespaceOnlyLine_ReportsColumnOne(string whitespace)
    {
        // Arrange: a document whose second line holds only whitespace
        var text = Yaml.Lines("a: 1", whitespace, "b: 2");

        // Act: check the document
        var findings = Check(text);

        // Assert: the whole run is trailing, so the column is 1
        Assert.Equal([new RuleFinding(2, 1, "trailing spaces")], findings);
    }

    /// <summary>
    ///     Validates that a last line without a terminator is checked.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Check_LastLineWithoutTerminator_IsChecked()
    {
        // Arrange: no final line feed, and trailing spaces on the last line
        var text = Yaml.LinesWithoutFinalNewline("a: 1", "b: 2" + Yaml.Spaces(2));

        // Act: check the document
        var findings = Check(text);

        // Assert: the last line is reported
        Assert.Equal([new RuleFinding(2, 5, "trailing spaces")], findings);
    }

    /// <summary>
    ///     Validates that the carriage return of a carriage return and line feed terminator is not trailing.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Check_CrlfLines_CarriageReturnIsNotTrailing()
    {
        // Arrange: lines that end with carriage return and line feed, one of them with a trailing space
        var text = Yaml.LinesCrlf("a: 1", "b: 2" + Yaml.Spaces(1), "c: 3");

        // Act: check the document
        var findings = Check(text);

        // Assert: only the line with the space is reported, at the column of the space
        Assert.Equal([new RuleFinding(2, 5, "trailing spaces")], findings);
    }

    /// <summary>
    ///     Validates that every offending line gets its own finding, in line order.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Check_SeveralLines_ReportsEachInOrder()
    {
        // Arrange: three of five lines end with whitespace
        var text = Yaml.Lines("a: 1 ", "b: 2", "c: 3  ", "d: 4", "  ");

        // Act: check the document
        var findings = Check(text);

        // Assert: three findings in line order
        Assert.Equal(
            [new RuleFinding(1, 5, "trailing spaces"), new RuleFinding(3, 5, "trailing spaces"), new RuleFinding(5, 1, "trailing spaces")],
            findings);
    }

    /// <summary>
    ///     Validates the compatibility rule that the trailing run must start with a space or a tab: a form
    ///     feed before the final space hides it, as in yamllint, while a space before a form feed is reported.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Check_FormFeedInRun_FollowsYamllintRule()
    {
        // Arrange: a lone form feed, a space then a form feed, and a form feed then a space
        var text = Yaml.Lines("a\u000c", "b \u000c", "c\u000c ");

        // Act: check the document
        var findings = Check(text);

        // Assert: only the line whose whitespace run starts with a space is reported
        Assert.Equal([new RuleFinding(2, 2, "trailing spaces")], findings);
    }

    /// <summary>
    ///     Validates that the column counts a character outside the Basic Multilingual Plane once.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Check_AstralCharacterBeforeSpaces_ColumnCountsCodePoints()
    {
        // Arrange: "a", one code point from two UTF-16 units, and a trailing space
        var text = Yaml.Lines("a" + char.ConvertFromUtf32(0x1F600) + " ");

        // Act: check the document
        var findings = Check(text);

        // Assert: the space is the third character
        Assert.Equal([new RuleFinding(1, 3, "trailing spaces")], findings);
    }

    /// <summary>
    ///     Validates that the empty text has no findings.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Check_EmptyText_ReportsNothing()
    {
        // Arrange: the empty text

        // Act: check the document
        var findings = Check(string.Empty);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the rule has its identifier and is created without options, and that any option is
    ///     reported as unknown.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Create_Options_AcceptsNoneAndRejectsAny()
    {
        // Arrange: no options, and an option that the rule does not have
        var none = new Dictionary<string, OptionValue>();
        var unknown = new Dictionary<string, OptionValue> { ["max"] = OptionValue.Integer(1) };

        // Act: create the rule both ways
        var created = TrailingSpacesRule.Descriptor.Create(none);
        var rejected = TrailingSpacesRule.Descriptor.Create(unknown);

        // Assert: the first creates the rule, the second reports the option
        Assert.Equal("trailing-spaces", created.Rule?.Id);
        Assert.Equal("trailing-spaces", TrailingSpacesRule.Descriptor.Id);
        Assert.Null(rejected.Rule);
        var problem = Assert.Single(rejected.Problems);
        Assert.Equal("max", problem.OptionName);
        Assert.Contains("unknown option", problem.Message);
    }

    /// <summary>
    ///     Validates that a null document is rejected immediately, before the result is enumerated.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: the rule
        var rule = CreateRule();

        // Act and assert: the call itself throws
        Assert.Throws<ArgumentNullException>(() => rule.Check(null!));
    }

    /// <summary>
    ///     Analyzes a text with the rule, through the contract of the fixable rules.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The fixes.</returns>
    private static List<RuleFix> Analyze(string text) => RuleFixing.Analyze(TrailingSpacesRule.Descriptor, text);

    /// <summary>
    ///     Validates that the fix of trailing spaces deletes exactly the run of whitespace at the end of the line.
    /// </summary>
    [Theory]
    [InlineData("a: 1   \nb: 2\n", 4, 7)]
    [InlineData("a: 1\t\n", 4, 5)]
    [InlineData("a: 1 \t \t\n", 4, 8)]
    [InlineData("a: 1   \r\nb: 2\r\n", 4, 7)]
    [InlineData("a: 1  ", 4, 6)]
    [InlineData("   \n", 0, 3)]
    [InlineData("a: 1 \f\n", 4, 6)]
    [InlineData("a: 1 \v \n", 4, 7)]
    public void TrailingSpacesRule_Analyze_TrailingWhitespace_DeletesTheWholeRun(string text, int start, int end)
    {
        // Arrange: a line that ends with a run of spaces, tabs, or other whitespace

        // Act: analyze the document
        var fixes = Analyze(text);

        // Assert: one fixable finding whose edit deletes the run and not the line terminator
        var fix = Assert.Single(fixes);
        Assert.True(fix.IsFixable);
        Assert.Equal([TextEdit.Delete(start, end)], fix.Edits);
    }

    /// <summary>
    ///     Validates that every line with trailing spaces has its own fix.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Analyze_SeveralLines_HaveOneFixEach()
    {
        // Arrange: three lines of which two end with spaces
        var text = Yaml.Lines("a: 1  ", "b: 2", "c: 3 ");

        // Act: analyze and apply
        var fixes = Analyze(text);

        // Assert: two fixes, and the text without the spaces
        Assert.Equal([1, 3], fixes.Select(f => f.Finding.Line));
        Assert.All(fixes, f => Assert.Single(f.Edits));
        Assert.Equal(Yaml.Lines("a: 1", "b: 2", "c: 3"), RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that a line that is not a trailing-space problem has no fix: a lone form feed, a line that
    ///     ends with text, and the empty file.
    /// </summary>
    [Theory]
    [InlineData("a: 1\f\n")]
    [InlineData("a: 1\n\n")]
    [InlineData("")]
    public void TrailingSpacesRule_Analyze_NoTrailingSpaces_ReturnsNoFixes(string text)
    {
        // Arrange: a text without trailing spaces

        // Act: analyze the document
        var fixes = Analyze(text);

        // Assert: nothing
        Assert.Empty(fixes);
    }

    /// <summary>
    ///     Validates that the offsets of the edit are UTF-16 offsets while the column of the finding counts code
    ///     points.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Analyze_SurrogatePairBeforeSpaces_UsesUtf16OffsetsForTheEdit()
    {
        // Arrange: a key outside the basic plane, followed by spaces at the end of the line
        var text = Yaml.Lines("\U0001F600: 1  ");

        // Act: analyze the document
        var fix = Assert.Single(Analyze(text));

        // Assert: the column counts the pair once, the edit starts after both units
        Assert.Equal(new RuleFinding(1, 5, "trailing spaces"), fix.Finding);
        Assert.Equal([TextEdit.Delete(5, 7)], fix.Edits);
    }

    /// <summary>
    ///     Validates that trailing spaces of the content of a block scalar, which are part of its value, have no fix:
    ///     the block scalar is never written as a quoted scalar and is left as it is, for literal and for folded
    ///     scalars, with every chomping indicator, with an indentation indicator, with LF and with CRLF.
    /// </summary>
    [Theory]
    [InlineData("|", "\n")]
    [InlineData(">", "\n")]
    [InlineData("|", "\r\n")]
    [InlineData(">", "\r\n")]
    [InlineData("|+", "\n")]
    [InlineData("|-", "\n")]
    [InlineData(">+", "\r\n")]
    [InlineData(">-", "\n")]
    [InlineData("|2", "\n")]
    [InlineData("|2-", "\r\n")]
    public void TrailingSpacesRule_Analyze_BlockScalarContent_HasNoFix(string indicator, string newLine)
    {
        // Arrange: a block scalar whose content line ends with two spaces
        var text = "a: " + indicator + newLine + "  x  " + newLine + "b: 1" + newLine;

        // Act: analyze the document
        var fix = Assert.Single(Analyze(text));

        // Assert: the finding stays, without edits and with the reason, and applying the fixes leaves the text as it is
        Assert.Equal(2, fix.Finding.Line);
        Assert.False(fix.IsFixable);
        Assert.Empty(fix.Edits);
        Assert.Equal(ScalarTextFixer.ReasonBlockSpaces, fix.Reason);
        Assert.Equal(text, RuleFixing.Apply(text, [fix]));
    }

    /// <summary>
    ///     Validates that every line of text of a block scalar that ends with spaces is reported without a fix, so
    ///     that the lines of a script stay as they are.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Analyze_SeveralLinesOfABlockScalar_HaveNoFix()
    {
        // Arrange: a literal scalar of three lines of which two end with spaces
        var text = Yaml.Lines("a: |", "  one  ", "  two", "  three ");

        // Act: analyze
        var fixes = Analyze(text);

        // Assert: both findings are reported and neither has a fix
        Assert.Equal([2, 4], fixes.Select(f => f.Finding.Line));
        Assert.All(fixes, f => Assert.False(f.IsFixable));
        Assert.All(fixes, f => Assert.Equal(ScalarTextFixer.ReasonBlockSpaces, f.Reason));
        Assert.Equal(text, RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that a line of spaces inside a block scalar that is no longer than the indentation of the scalar
    ///     is an empty line, whose spaces are deleted without changing the scalar, for literal and folded scalars,
    ///     with chomping and indentation indicators, with LF and with CRLF.
    /// </summary>
    [Theory]
    [InlineData("|", "\n")]
    [InlineData(">", "\n")]
    [InlineData("|", "\r\n")]
    [InlineData("|+", "\n")]
    [InlineData("|-", "\r\n")]
    [InlineData(">+", "\n")]
    [InlineData("|2", "\n")]
    public void TrailingSpacesRule_Analyze_EmptyLineInsideBlockScalar_HasADeletionAsItsFix(string indicator, string newLine)
    {
        // Arrange: a block scalar with a line of two spaces inside it, which is the indentation of the scalar
        var text = "a: " + indicator + newLine + "  x" + newLine + "  " + newLine + "  y" + newLine + "b: 1  " + newLine;

        // Act: analyze the document
        var fixes = Analyze(text);

        // Assert: both lines are fixed by deleting the spaces, and the block stays a block
        Assert.Equal([3, 5], fixes.Select(f => f.Finding.Line));
        Assert.All(fixes, f => Assert.True(f.IsFixable));
        Assert.Equal(
            "a: " + indicator + newLine + "  x" + newLine + newLine + "  y" + newLine + "b: 1" + newLine,
            RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that a line of spaces inside a block scalar that is longer than the indentation is content and
    ///     has no fix, while the key line after the scalar is fixed.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Analyze_BlankLineInsideBlockScalarWithContent_HasNoFix()
    {
        // Arrange: a literal scalar with a line of three spaces inside it, one more than the indentation
        var text = Yaml.Lines("a: |", "  x", "   ", "  y", "b: 1  ");

        // Act: analyze the document
        var fixes = Analyze(text);

        // Assert: the blank line has no fix; the key line has its own fix
        Assert.Equal([3, 5], fixes.Select(f => f.Finding.Line));
        Assert.Equal([false, true], fixes.Select(f => f.IsFixable));
        Assert.Equal(ScalarTextFixer.ReasonBlockSpaces, fixes[0].Reason);
        Assert.Equal(Yaml.Lines("a: |", "  x", "   ", "  y", "b: 1"), RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that the empty lines of a block scalar are trimmed while the lines of text keep their spaces,
    ///     and that the block stays a block.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Analyze_EmptyLineAndTextLineOfABlockScalar_TrimsOnlyTheEmptyLine()
    {
        // Arrange: a literal scalar with a text line that ends with spaces and an empty line of spaces
        var text = Yaml.Lines("a: |", "  one  ", "  ", "  two");

        // Act: analyze
        var fixes = Analyze(text);

        // Assert: the text line has no fix, the empty line is trimmed
        Assert.Equal([false, true], fixes.Select(f => f.IsFixable));
        Assert.Equal(Yaml.Lines("a: |", "  one  ", string.Empty, "  two"), RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that the spaces after the header of a block scalar, with and without a comment, are fixed.
    /// </summary>
    [Theory]
    [InlineData("a: |  \n  x\n", "a: |\n  x\n")]
    [InlineData("a: | # note  \n  x\n", "a: | # note\n  x\n")]
    [InlineData("a: >-  \r\n  x\r\n", "a: >-\r\n  x\r\n")]
    public void TrailingSpacesRule_Analyze_BlockScalarHeaderWithTrailingSpaces_IsTrimmed(string text, string expected)
    {
        // Arrange: a block scalar whose header line ends with spaces

        // Act: analyze the document
        var fix = Assert.Single(Analyze(text));

        // Assert: the spaces are deleted and the block scalar and its comment are kept
        Assert.True(fix.IsFixable);
        Assert.Equal(expected, RuleFixing.Apply(text, [fix]));
    }

    /// <summary>
    ///     Validates that trailing spaces inside a multi-line scalar of another style are deleted when the value is
    ///     the same without them.
    /// </summary>
    [Theory]
    [InlineData("a: x  \n  y\n", "a: x\n  y\n")]
    [InlineData("a: 'x  \n  y'\n", "a: 'x\n  y'\n")]
    [InlineData("a: \"x  \n  y\"\n", "a: \"x\n  y\"\n")]
    public void TrailingSpacesRule_Analyze_MultiLineScalar_KeepsItsValue(string text, string expected)
    {
        // Arrange: a scalar over two lines whose first line ends with spaces

        // Act: analyze and apply every fix
        var fixes = Analyze(text);

        // Assert: the text after the fixes
        Assert.Equal(expected, RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that an escaped white space at the end of a line of a double-quoted scalar is part of the value:
    ///     the finding is refused with the reason, and the scalar is not written in another style.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Analyze_MultiLineScalarWithEscapedWhitespace_IsRefusedWithReason()
    {
        // Arrange: a double-quoted scalar over two lines whose first line ends with an escaped tab
        var text = "a: \"x\\\t\n  y\"\n";

        // Act: analyze the document
        var fix = Assert.Single(Analyze(text));

        // Assert: no edits, the reason of a multi-line scalar, and the text is as it was
        Assert.False(fix.IsFixable);
        Assert.Equal(ScalarTextFixer.ReasonScalarWhitespace, fix.Reason);
        Assert.Equal(text, RuleFixing.Apply(text, [fix]));
    }

    /// <summary>
    ///     Validates that the line limit of the context does not make the fixer rewrite a block scalar: the scalar is
    ///     left as it is whatever the limit.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Analyze_BlockScalarWithLineLimit_IsLeftAsItIs()
    {
        // Arrange: a literal scalar with a long line that ends with spaces, and a limit of 20
        var text = Yaml.Lines("a: |", "  aaa bbb ccc ddd eee fff ggg hhh  ");

        // Act: analyze with the limit
        var fix = Assert.Single(RuleFixing.Analyze(TrailingSpacesRule.Descriptor, text, new FixContext("\n", 20)));

        // Assert: no fix, and the text is as it was
        Assert.False(fix.IsFixable);
        Assert.Equal(text, RuleFixing.Apply(text, [fix]));
    }

    /// <summary>
    ///     Validates the contract of a fixable rule: it has a layout phase, no data relaxation, and rejects null
    ///     arguments.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Analyze_Contract_PhaseRelaxationAndNullArguments()
    {
        // Arrange: the rule and a document
        var rule = RuleFixing.Create(TrailingSpacesRule.Descriptor);
        var document = SourceDocument.Create("a: 1\n");

        // Act and assert: the phase and the relaxation, and the null checks that fire when the method is called
        Assert.Equal(FixPhase.Layout, rule.Phase);
        Assert.Equal(DataRelaxation.None, rule.Relaxation);
        Assert.Equal(RuleFixability.Partial, TrailingSpacesRule.Descriptor.Fixability);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Analyze(null!, FixContext.Default)).ParamName);
        Assert.Equal("context", Assert.Throws<ArgumentNullException>(() => rule.Analyze(document, null!)).ParamName);
    }

    /// <summary>
    ///     Validates that the fix removes the trailing whitespace of every kind and leaves nothing to report.
    /// </summary>
    [Theory]
    [InlineData("a: 1   \nb: 2 # c\t\nc: 3\n", "a: 1\nb: 2 # c\nc: 3\n")]
    [InlineData("a: 1   \r\nb: 2 # c\t\r\n", "a: 1\r\nb: 2 # c\r\n")]
    [InlineData("a: 1  ", "a: 1")]
    [InlineData("   \n", "\n")]
    [InlineData("a: 1 # note   \n", "a: 1 # note\n")]
    [InlineData("a: 1\n---\nb: 2  \n", "a: 1\n---\nb: 2\n")]
    [InlineData("a: [1,   \n  2]  \n", "a: [1,\n  2]\n")]
    [InlineData("a: \"x  \n  y\"\n", "a: \"x\n  y\"\n")]
    [InlineData("a: x  \n  y\n", "a: x\n  y\n")]
    [InlineData("", "")]
    public void TrailingSpacesRule_Fix_TrailingWhitespace_IsRemoved(string text, string expected)
    {
        // Arrange: a document with trailing whitespace in block, flow, comment, and multi-line scalar positions

        // Act: fix with only this rule enabled (the shared checks of the fix run inside)
        var fixedFile = FixSupport.FixOnly(text, "trailing-spaces");

        // Assert: the whitespace is gone, everything else is as it was, and nothing remains to report
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
        Assert.Empty(fixedFile.RefusedFixes);
    }

    /// <summary>
    ///     Validates that each fixed line is reported once as an applied fix of the rule.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Fix_TwoLines_AreReportedAsAppliedFixes()
    {
        // Arrange: two lines with trailing spaces
        var text = Yaml.Lines("a: 1  ", "b: 2 ");

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "trailing-spaces");

        // Assert: two applied fixes of the rule, on lines 1 and 2
        Assert.Equal([("trailing-spaces", 1), ("trailing-spaces", 2)], fixedFile.AppliedFixes.Select(f => (f.RuleId, f.Line)));
    }

    /// <summary>
    ///     Validates that trailing spaces in block scalar content are not fixed: the block scalar stays a block
    ///     scalar as it is, the problem is still reported, and the other lines of the document are fixed.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Fix_BlockScalarContent_IsLeftUnchangedAndReported()
    {
        // Arrange: a literal scalar whose content ends with spaces, and a key line that does as well
        var text = Yaml.Lines("a: |", "  x  ", "b: 1  ");

        // Act: fix (the shared checks verify that the value is the same)
        var fixedFile = FixSupport.FixOnly(text, "trailing-spaces");

        // Assert: the block scalar is as it was, the key line changed, and the block scalar line remains reported
        Assert.Equal(Yaml.Lines("a: |", "  x  ", "b: 1"), fixedFile.FixedText);
        var remaining = Assert.Single(fixedFile.RemainingProblems);
        Assert.Equal("trailing-spaces", remaining.RuleId);
        Assert.Equal(2, remaining.Line);
        Assert.False(remaining.Fixable);
        var refused = Assert.Single(fixedFile.RefusedFixes);
        Assert.Equal(("trailing-spaces", 2, ScalarTextFixer.ReasonBlockSpaces), (refused.RuleId, refused.Line, refused.Reason));
    }

    /// <summary>
    ///     Validates that literal and folded block scalars with trailing spaces on their lines of text are refused and
    ///     reported with the reason, and keep their style, while the spaces of the header line and of an empty line
    ///     and the spaces after the block are fixed.
    /// </summary>
    [Theory]
    [InlineData("|", "\n")]
    [InlineData(">", "\n")]
    [InlineData("|+", "\r\n")]
    [InlineData(">-", "\n")]
    [InlineData("|2", "\n")]
    public void TrailingSpacesRule_Fix_LiteralAndFoldedBlocks_AreRefusedAndKeepTheirStyle(string indicator, string newLine)
    {
        // Arrange: a block with spaces on its header, on a text line, on an empty line, and on the key behind it
        var text = string.Join(newLine, "a: " + indicator + "  ", "  one  ", "  ", "  two", "b: 1  ", string.Empty);

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "trailing-spaces");

        // Assert: the text line is kept with its spaces, the rest is fixed, and the refusal names the line
        Assert.Equal(string.Join(newLine, "a: " + indicator, "  one  ", string.Empty, "  two", "b: 1", string.Empty), fixedFile.FixedText);
        var refused = Assert.Single(fixedFile.RefusedFixes);
        Assert.Equal(("trailing-spaces", 2, ScalarTextFixer.ReasonBlockSpaces), (refused.RuleId, refused.Line, refused.Reason));
        Assert.StartsWith("a: " + indicator + newLine, fixedFile.FixedText, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the spaces that end the header line of a block scalar are fixed, whatever its indicators and
    ///     comment, and that the scalar keeps its style.
    /// </summary>
    [Theory]
    [InlineData("a: |  \n  x\n", "a: |\n  x\n")]
    [InlineData("a: >2+ # note  \n   x\n", "a: >2+ # note\n   x\n")]
    [InlineData("a: |-  \r\n  x\r\n", "a: |-\r\n  x\r\n")]
    public void TrailingSpacesRule_Fix_BlockHeaderSpaces_AreRemoved(string text, string expected)
    {
        // Arrange: a block scalar whose header line ends with spaces

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "trailing-spaces");

        // Assert: fixed, nothing refused, nothing left
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RefusedFixes);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that a line of more spaces than the indentation of a block scalar is content and is refused.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Fix_LineLongerThanTheIndentation_IsRefused()
    {
        // Arrange: a literal scalar with a line of three spaces between two lines of text indented by two
        var text = Yaml.Lines("a: |", "  x", "   ", "  y");

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "trailing-spaces");

        // Assert: the text is as it was and the refusal is reported
        Assert.Equal(text, fixedFile.FixedText);
        var refused = Assert.Single(fixedFile.RefusedFixes);
        Assert.Equal(ScalarTextFixer.ReasonBlockSpaces, refused.Reason);
    }

    /// <summary>
    ///     Validates that an escaped white space in a multi-line scalar is refused through the engine and the scalar
    ///     keeps its quotes.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Fix_EscapedWhitespaceInMultiLineScalar_IsRefusedAndKeepsItsStyle()
    {
        // Arrange: a double-quoted scalar whose first line ends with an escaped tab
        var text = "a: \"x\\\t\n  y\"\n";

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "trailing-spaces");

        // Assert: unchanged, refused with the reason of a multi-line scalar
        Assert.Equal(text, fixedFile.FixedText);
        var refused = Assert.Single(fixedFile.RefusedFixes);
        Assert.Equal(ScalarTextFixer.ReasonScalarWhitespace, refused.Reason);
    }

    /// <summary>
    ///     Validates that the empty lines and the header of a block scalar are trimmed by the fix, that the lines of
    ///     text are kept, and that a second fix changes nothing.
    /// </summary>
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void TrailingSpacesRule_Fix_BlockScalarContent_TrimsWhatIsNotValueAndIsStable(string newLine)
    {
        // Arrange: a script with trailing spaces on a text line, an empty line of spaces, and the header
        var text = string.Join(newLine, "a:", "  b: |  ", "    #!/bin/bash -xe   ", "    ", "    echo done", string.Empty);

        // Act: fix twice
        var once = FixSupport.FixOnly(text, "trailing-spaces");
        var twice = FixSupport.FixOnly(once.FixedText, "trailing-spaces");

        // Assert: only the header and the empty line changed, one problem remains, and the second fix has nothing to do
        Assert.Equal(string.Join(newLine, "a:", "  b: |", "    #!/bin/bash -xe   ", string.Empty, "    echo done", string.Empty), once.FixedText);
        Assert.Equal([3], once.RemainingProblems.Select(p => p.Line));
        Assert.Equal(once.FixedText, twice.FixedText);
        Assert.Empty(twice.AppliedFixes);
    }

    /// <summary>
    ///     Validates that a rule that is turned off by a directive comment is not fixed in the region.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Fix_DisabledByDirective_IsNotFixedInTheDisabledRegion()
    {
        // Arrange: trailing spaces before, inside, and after a region where the rule is disabled
        var text = Yaml.Lines(
            "a: 1  ",
            "# yamllint disable rule:trailing-spaces",
            "b: 2  ",
            "# yamllint enable rule:trailing-spaces",
            "c: 3  ");

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "trailing-spaces");

        // Assert: only the lines outside of the region are fixed
        Assert.Equal(
            Yaml.Lines("a: 1", "# yamllint disable rule:trailing-spaces", "b: 2  ", "# yamllint enable rule:trailing-spaces", "c: 3"),
            fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that a document with a syntax error is never changed.
    /// </summary>
    [Fact]
    public void TrailingSpacesRule_Fix_SyntaxError_LeavesTheTextUnchanged()
    {
        // Arrange: a document with an unclosed flow sequence and trailing spaces
        var text = Yaml.Lines("a: 1  ", "b: [1, 2  ");

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "trailing-spaces");

        // Assert: the text is as it was, and the syntax error is still reported
        Assert.Equal(text, fixedFile.FixedText);
        Assert.Contains(fixedFile.RemainingProblems, p => p.RuleId == "syntax");
    }
}
