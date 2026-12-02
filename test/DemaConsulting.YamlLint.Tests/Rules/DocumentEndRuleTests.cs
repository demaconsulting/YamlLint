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
///     Unit tests for <see cref="DocumentEndRule"/>.
/// </summary>
/// <remarks>
///     The expected findings are the output of yamllint 1.38 for the same texts, except for a single line of text
///     without a final line break, where yamllint reports line 0 and this rule reports line 1. Documents are
///     built from lines so that line endings and a missing final line feed are explicit. Directive comments are
///     applied by the linting engine, not by the rule; the engine tests cover them.
/// </remarks>
public class DocumentEndRuleTests
{
    /// <summary>
    ///     The message that the rule reports when the marker is missing.
    /// </summary>
    private const string Missing = "missing document end \"...\"";

    /// <summary>
    ///     The message that the rule reports when the marker is present but forbidden.
    /// </summary>
    private const string Forbidden = "found forbidden document end \"...\"";

    /// <summary>
    ///     Creates the rule from the given options.
    /// </summary>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The creation result.</returns>
    private static RuleCreation Create(params (string Name, OptionValue Value)[] options) =>
        DocumentEndRule.Descriptor.Create(options.ToDictionary(o => o.Name, o => o.Value));

    /// <summary>
    ///     Checks a text with a rule created with the given value of <c>present</c>.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="present">The value of the option, or <see langword="null"/> to use the default.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string text, bool? present = null)
    {
        var rule = (present is null ? Create() : Create(("present", OptionValue.Boolean(present.Value)))).Rule!;
        return [.. rule.Check(SourceDocument.Create(text))];
    }

    /// <summary>
    ///     Validates that, by default, a document that ends the text without the marker is reported at the end.
    /// </summary>
    [Fact]
    public void DocumentEndRule_Check_NoOptions_RequiresMarkerAndReportsLastLine()
    {
        // Arrange: a document with a start marker and without an end marker
        var text = Yaml.Lines("---", "a: 1", "b: 2");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding at column 1 of the last line
        Assert.Equal([new RuleFinding(3, 1, Missing)], findings);
    }

    /// <summary>
    ///     Validates the line of the finding at the end of the text, with and without a final line break.
    /// </summary>
    [Theory]
    [InlineData("---\na: 1\n", 2)]
    [InlineData("---\na: 1", 1)]
    [InlineData("---\na: 1\nb: 2", 2)]
    [InlineData("a: 1\n", 1)]
    [InlineData("---\n", 1)]
    [InlineData("--- a\n", 1)]
    [InlineData("%YAML 1.2\n---\na\n", 3)]
    [InlineData("# c\n---\na: 1\n\n\n", 5)]
    public void DocumentEndRule_Check_EndOfText_ReportsLineOfLastLineFeed(string text, int line)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the end of the stream is reported once, at column 1 of the expected line
        Assert.Equal([new RuleFinding(line, 1, Missing)], findings);
    }

    /// <summary>
    ///     Validates that a single line without a line break is reported on line 1, where yamllint reports line 0.
    /// </summary>
    [Fact]
    public void DocumentEndRule_Check_SingleLineWithoutLineBreak_IsReportedOnLineOne()
    {
        // Arrange: one line without any line break
        const string text = "a: 1";

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: line 1, never line 0
        Assert.Equal([new RuleFinding(1, 1, Missing)], findings);
    }

    /// <summary>
    ///     Validates that a document that ends with the marker is not reported.
    /// </summary>
    [Theory]
    [InlineData("---\na: 1\n...\n")]
    [InlineData("---\na: 1\n...")]
    [InlineData("a: 1\n...\n")]
    [InlineData("---\na: 1\n...\n---\nb: 2\n...\n")]
    public void DocumentEndRule_Check_MarkerPresent_ReportsNothing(string text)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that text without content is not reported.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("\n")]
    [InlineData("# only a comment\n")]
    [InlineData("# one\n# two")]
    public void DocumentEndRule_Check_NoContent_ReportsNothing(string text)
    {
        // Arrange: the text under test

        // Act: check with the defaults and with the marker forbidden
        var findings = Check(text);
        var forbidden = Check(text, present: false);

        // Assert: nothing is reported either way, because there is no content and no marker
        Assert.Empty(findings);
        Assert.Empty(forbidden);
    }

    /// <summary>
    ///     Validates that a document that is followed by another one without the marker is reported at the
    ///     marker of the next document, and that the end of the stream is reported too.
    /// </summary>
    [Theory]
    [InlineData("---\na: 1\n---\nb: 2\n", new[] { 3, 4 })]
    [InlineData("a: 1\n---\nb: 2\n...\n", new[] { 2 })]
    [InlineData("---\na: 1\n...\n---\nb: 2\n", new[] { 5 })]
    [InlineData("---\n- a\n- b\n---\n- c\n", new[] { 4, 5 })]
    public void DocumentEndRule_Check_DocumentFollowedByDocument_ReportsAtNextMarker(string text, int[] lines)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding at column 1 of each expected line
        Assert.Equal(lines.Select(l => new RuleFinding(l, 1, Missing)), findings);
    }

    /// <summary>
    ///     Validates that two markers in a row at the end report both, at the same position.
    /// </summary>
    [Theory]
    [InlineData("---\na: 1\n---\n", 3)]
    [InlineData("---\n---\n", 2)]
    public void DocumentEndRule_Check_EmptyDocumentAtEnd_ReportsTwiceAtSamePosition(string text, int line)
    {
        // Arrange: a start marker that follows a document or another marker, at the end of the text

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the marker and the end of the stream are both reported, at the same position
        Assert.Equal(Enumerable.Repeat(new RuleFinding(line, 1, Missing), 2), findings);
    }

    /// <summary>
    ///     Validates that a directive before a start marker does not need an end marker.
    /// </summary>
    [Fact]
    public void DocumentEndRule_Check_DirectiveBeforeMarker_NeedsNoEndMarkerBeforeIt()
    {
        // Arrange: two documents, the second with a directive, the first with an end marker
        var text = Yaml.Lines("---", "a: 1", "...", "%YAML 1.2", "---", "b: 2", "...");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that, with the option turned off, each end marker is reported at its own position.
    /// </summary>
    [Theory]
    [InlineData("---\na: 1\n...\n", new[] { 3 })]
    [InlineData("a: 1\n...\n", new[] { 2 })]
    [InlineData("---\na: 1\n...\n---\nb: 2\n...\n", new[] { 3, 6 })]
    [InlineData("---\na: 1\n", new int[0])]
    [InlineData("---\na: 1\n---\nb: 2\n", new int[0])]
    [InlineData("", new int[0])]
    [InlineData("# only a comment\n", new int[0])]
    public void DocumentEndRule_Check_PresentFalse_ReportsEachMarker(string text, int[] lines)
    {
        // Arrange: the text under test

        // Act: check with the marker forbidden
        var findings = Check(text, present: false);

        // Assert: one finding with the forbidden message at column 1 of each marker
        Assert.Equal(lines.Select(l => new RuleFinding(l, 1, Forbidden)), findings);
    }

    /// <summary>
    ///     Validates that, with the option explicitly on, the rule behaves as by default.
    /// </summary>
    [Fact]
    public void DocumentEndRule_Check_PresentTrue_BehavesAsDefault()
    {
        // Arrange: a document without an end marker
        var text = Yaml.Lines("---", "a: 1");

        // Act: check with and without the explicit option
        var explicitly = Check(text, present: true);
        var byDefault = Check(text);

        // Assert: the same finding
        Assert.Equal(byDefault, explicitly);
        Assert.Single(explicitly);
    }

    /// <summary>
    ///     Validates that carriage return line feed endings give the same findings as line feed endings.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DocumentEndRule_Check_CrlfAndLf_GiveSameFindings(bool present)
    {
        // Arrange: documents with and without end markers, in both line endings
        string[][] documents = [["---", "a: 1", "---", "b: 2"], ["---", "a: 1", "...", "---", "b: 2", "..."], ["a: 1"]];

        foreach (var lines in documents)
        {
            // Act: check both
            var lf = Check(Yaml.Lines(lines), present);
            var crlf = Check(Yaml.LinesCrlf(lines), present);

            // Assert: the same findings
            Assert.Equal(lf, crlf);
        }
    }

    /// <summary>
    ///     Validates that the lines of the findings count only line feeds, and are not shifted by an astral
    ///     character in the text.
    /// </summary>
    [Fact]
    public void DocumentEndRule_Check_AstralCharacter_DoesNotShiftTheLine()
    {
        // Arrange: a document with an astral character in a comment
        var text = Yaml.Lines("---", "# \U0001F600", "a: 1");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the end of the text is on line 3, column 1
        Assert.Equal([new RuleFinding(3, 1, Missing)], findings);
    }

    /// <summary>
    ///     Validates that a syntax error that stops the scanner leaves no end of the stream, so nothing is reported
    ///     at the end, and that a start marker before the error is still checked.
    /// </summary>
    [Fact]
    public void DocumentEndRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError()
    {
        // Arrange: two documents, the second with a quoted scalar that is never closed
        var text = Yaml.Lines("---", "a: 1", "---", "b: 'x");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the missing end before the second marker is reported, and no end of the stream is
        Assert.Equal([new RuleFinding(3, 1, Missing)], findings);
    }

    /// <summary>
    ///     Validates that the option defaults are accepted and that the rule has its identifier.
    /// </summary>
    [Fact]
    public void DocumentEndRule_Create_NoOptions_CreatesRuleWithId()
    {
        // Arrange: no options

        // Act: create the rule
        var creation = Create();

        // Assert: a rule with the identifier and no problems
        Assert.Empty(creation.Problems);
        Assert.Equal("document-end", Assert.IsType<DocumentEndRule>(creation.Rule).Id);
        Assert.Equal("document-end", DocumentEndRule.Descriptor.Id);
    }

    /// <summary>
    ///     Validates that a value of the wrong kind is reported with the option name and that no rule is created.
    /// </summary>
    [Theory]
    [InlineData("integer")]
    [InlineData("text")]
    [InlineData("quoted")]
    [InlineData("list")]
    public void DocumentEndRule_Create_PresentOfWrongKind_ReportsOptionProblem(string kind)
    {
        // Arrange: a value that is not a boolean
        OptionValue value = kind switch
        {
            "integer" => OptionValue.Integer(1),
            "text" => OptionValue.Text("yes"),
            "quoted" => OptionValue.Text("true"),
            _ => OptionValue.List(["true"])
        };

        // Act: create the rule
        var creation = Create(("present", value));

        // Assert: no rule, and one problem that names the option and what is accepted
        Assert.Null(creation.Rule);
        var problem = Assert.Single(creation.Problems);
        Assert.Equal("present", problem.OptionName);
        Assert.Equal("option \"present\" must be true or false", problem.Message);
    }

    /// <summary>
    ///     Validates that an unknown option is reported together with an invalid one.
    /// </summary>
    [Fact]
    public void DocumentEndRule_Create_UnknownAndInvalidOptions_AreReportedTogether()
    {
        // Arrange: an unknown option and an invalid value
        var creation = Create(("forbid", OptionValue.Boolean(true)), ("present", OptionValue.Integer(1)));

        // Act and assert: no rule, and both options are named
        Assert.Null(creation.Rule);
        Assert.Equal(["forbid", "present"], creation.Problems.Select(p => p.OptionName).Order(StringComparer.Ordinal));
        Assert.Contains("the allowed options are: present", creation.Problems.First(p => p.OptionName == "forbid").Message);
    }

    /// <summary>
    ///     Validates that a null document is rejected when the rule is called, not when the findings are read.
    /// </summary>
    [Fact]
    public void DocumentEndRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: a rule with the defaults
        var rule = Create().Rule!;

        // Act and assert: the call throws without enumerating the result
        var exception = Assert.Throws<ArgumentNullException>(() => rule.Check(null!));
        Assert.Equal("document", exception.ParamName);
    }

    /// <summary>
    ///     Analyzes a text with the rule created with the given value of <c>present</c>.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="present">The value of the option, or <see langword="null"/> for the default.</param>
    /// <param name="newLine">The line terminator of the fix context.</param>
    /// <returns>The fixes.</returns>
    private static List<RuleFix> Analyze(string text, bool? present = null, string newLine = "\n") =>
        present is null
            ? RuleFixing.Analyze(DocumentEndRule.Descriptor, text, new FixContext(newLine))
            : RuleFixing.Analyze(DocumentEndRule.Descriptor, text, new FixContext(newLine), RuleFixing.Bool("present", present.Value));

    /// <summary>
    ///     Validates that the end marker is appended at the end of the text, after a line break when the text lacks
    ///     one.
    /// </summary>
    [Theory]
    [InlineData("a: 1\n", "\n", 1, "a: 1\n...\n")]
    [InlineData("a: 1", "\n", 1, "a: 1\n...\n")]
    [InlineData("a: 1\r\n", "\r\n", 1, "a: 1\r\n...\r\n")]
    [InlineData("a: 1", "\r\n", 1, "a: 1\r\n...\r\n")]
    [InlineData("a: 1\nb: 2\n", "\n", 2, "a: 1\nb: 2\n...\n")]
    [InlineData("a: 1\n# end\n", "\n", 2, "a: 1\n# end\n...\n")]
    [InlineData("a: 1\n\n\n", "\n", 3, "a: 1\n\n\n...\n")]
    [InlineData("- a\n- b", "\n", 1, "- a\n- b\n...\n")]
    [InlineData("[1, 2]\n", "\n", 1, "[1, 2]\n...\n")]
    public void DocumentEndRule_Analyze_MarkerMissingAtEndOfText_AppendsIt(string text, string newLine, int line, string expected)
    {
        // Arrange: a document that ends the text without an end marker, with or without a final terminator

        // Act: analyze with a context that writes the given terminator
        var fixes = Analyze(text, newLine: newLine);

        // Assert: one finding at the end of the text, one insertion at the end of the text
        var fix = Assert.Single(fixes);
        Assert.Equal(new RuleFinding(line, 1, Missing), fix.Finding);
        var edit = Assert.Single(fix.Edits);
        Assert.Equal(text.Length, edit.Start);
        Assert.Equal(expected, RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that the end marker is inserted in front of the next start marker, which ends a document that
    ///     has no end marker.
    /// </summary>
    [Fact]
    public void DocumentEndRule_Analyze_MarkerMissingBeforeNextDocument_InsertsItInFrontOfTheStartMarker()
    {
        // Arrange: two documents, the first without an end marker
        var text = Yaml.Lines("a: 1", "---", "b: 2", "...");

        // Act: analyze
        var fix = Assert.Single(Analyze(text));

        // Assert: the finding is on the line of the start marker, and the insertion is at the start of that line
        Assert.Equal(new RuleFinding(2, 1, Missing), fix.Finding);
        Assert.Equal([TextEdit.Insert(5, "...\n")], fix.Edits);
    }

    /// <summary>
    ///     Validates that every document gets an end marker: the ones in front of start markers and the last one.
    /// </summary>
    [Theory]
    [InlineData("a: 1\n---\nb: 2\n", "a: 1\n...\n---\nb: 2\n...\n")]
    [InlineData("---\na: 1\n---\nb: 2\n---\nc: 3\n", "---\na: 1\n...\n---\nb: 2\n...\n---\nc: 3\n...\n")]
    [InlineData("a: 1\r\n---\r\nb: 2\r\n", "a: 1\r\n...\r\n---\r\nb: 2\r\n...\r\n")]
    [InlineData("a: 1\n...\n---\nb: 2\n", "a: 1\n...\n---\nb: 2\n...\n")]
    [InlineData("a: 1\n...\n---\nb: 2\n...\n", "a: 1\n...\n---\nb: 2\n...\n")]
    [InlineData("%YAML 1.1\n---\na: 1\n...\n", "%YAML 1.1\n---\na: 1\n...\n")]
    [InlineData("---\n", "---\n...\n")]
    [InlineData("", "")]
    [InlineData("# only a comment\n", "# only a comment\n")]
    public void DocumentEndRule_Analyze_Documents_AreGivenAnEndMarkerOnlyWhenTheyLackOne(string text, string expected)
    {
        // Arrange: streams of one or more documents, with and without end markers

        // Act: analyze with the context of the document
        var fixes = Analyze(text, newLine: text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n");

        // Assert: the text after the edits
        Assert.Equal(expected, RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that a forbidden end marker alone on its line is deleted with the line, and one with a
    ///     comment is deleted with the blanks behind it.
    /// </summary>
    [Theory]
    [InlineData("a: 1\n...\n", 2, 5, 9, "a: 1\n")]
    [InlineData("a: 1\r\n...\r\n", 2, 6, 11, "a: 1\r\n")]
    [InlineData("a: 1\n...   \n", 2, 5, 12, "a: 1\n")]
    [InlineData("a: 1\n... # c\n", 2, 5, 9, "a: 1\n# c\n")]
    [InlineData("a: 1\n...", 2, 5, 8, "a: 1\n")]
    public void DocumentEndRule_Analyze_ForbiddenMarker_IsDeleted(string text, int line, int start, int end, string expected)
    {
        // Arrange: an end marker alone on its line, or followed by a comment

        // Act: analyze with present set to false
        var fixes = Analyze(text, present: false);

        // Assert: one finding at the marker, the marker (and its line when alone) is deleted
        var fix = Assert.Single(fixes);
        Assert.Equal(new RuleFinding(line, 1, Forbidden), fix.Finding);
        Assert.Equal([TextEdit.Delete(start, end)], fix.Edits);
        Assert.Equal(expected, RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that no end markers means nothing to fix when they are forbidden.
    /// </summary>
    [Fact]
    public void DocumentEndRule_Analyze_ForbiddenAndNoMarker_ReturnsNoFixes()
    {
        // Arrange: a stream without end markers
        var text = Yaml.Lines("a: 1", "---", "b: 2");

        // Act: analyze with present set to false
        var fixes = Analyze(text, present: false);

        // Assert: nothing
        Assert.Empty(fixes);
    }

    /// <summary>
    ///     Validates the contract of a fixable rule: layout phase, no relaxation, and null arguments rejected.
    /// </summary>
    [Fact]
    public void DocumentEndRule_Analyze_Contract_PhaseRelaxationAndNullArguments()
    {
        // Arrange: the rule and a document
        var rule = RuleFixing.Create(DocumentEndRule.Descriptor);
        var document = SourceDocument.Create("a: 1\n");

        // Act and assert: phase, relaxation, and the named null arguments
        Assert.Equal(FixPhase.Layout, rule.Phase);
        Assert.Equal(DataRelaxation.None, rule.Relaxation);
        Assert.Equal(RuleFixability.Partial, DocumentEndRule.Descriptor.Fixability);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Analyze(null!, FixContext.Default)).ParamName);
        Assert.Equal("context", Assert.Throws<ArgumentNullException>(() => rule.Analyze(document, null!)).ParamName);
    }

    /// <summary>
    ///     Validates that the fix adds the end markers end to end, with the terminator of the document.
    /// </summary>
    [Theory]
    [InlineData("a: 1\n", "a: 1\n...\n")]
    [InlineData("a: 1", "a: 1\n...\n")]
    [InlineData("a: 1\r\n", "a: 1\r\n...\r\n")]
    [InlineData("a: 1\r\nb: 2", "a: 1\r\nb: 2\r\n...\r\n")]
    [InlineData("a: 1\n---\nb: 2\n", "a: 1\n...\n---\nb: 2\n...\n")]
    [InlineData("---\na: 1\n---\nb: 2\n", "---\na: 1\n...\n---\nb: 2\n...\n")]
    [InlineData("[1, 2]\n", "[1, 2]\n...\n")]
    [InlineData("a: |\n  x\n", "a: |\n  x\n...\n")]
    [InlineData("a: 1\n...\n", "a: 1\n...\n")]
    [InlineData("", "")]
    public void DocumentEndRule_Fix_MarkerMissing_IsAdded(string text, string expected)
    {
        // Arrange: documents of block, flow, scalar, and multi-document forms

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(text, "document-end");

        // Assert: the end markers are in place, and nothing remains
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
        Assert.Empty(fixedFile.RefusedFixes);
    }

    /// <summary>
    ///     Validates that a forbidden end marker is removed end to end when the data allows it.
    /// </summary>
    [Theory]
    [InlineData("a: 1\n...\n", "a: 1\n")]
    [InlineData("a: 1\r\n...\r\n", "a: 1\r\n")]
    [InlineData("a: 1\n...\n---\nb: 2\n...\n", "a: 1\n---\nb: 2\n")]
    [InlineData("a: 1\n... # c\n", "a: 1\n# c\n")]
    [InlineData("a: 1\n", "a: 1\n")]
    [InlineData("", "")]
    public void DocumentEndRule_Fix_ForbiddenMarker_IsRemoved(string text, string expected)
    {
        // Arrange: documents with end markers that a start marker or the end of the text makes redundant

        // Act: fix with present set to false
        var fixedFile = FixSupport.FixOnly(text, "document-end", RuleFixing.Bool("present", false));

        // Assert: the markers are gone, and nothing remains
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
        Assert.Empty(fixedFile.RefusedFixes);
    }

    /// <summary>
    ///     Validates that an end marker that is followed by a document without start marker is left alone: the text is a
    ///     syntax error for yamllint, so the fixing engine does not change it.
    /// </summary>
    [Fact]
    public void DocumentEndRule_Fix_ForbiddenMarkerBeforeBareDocument_IsRefused()
    {
        // Arrange: two documents, the second without a start marker, separated by an end marker
        var text = Yaml.Lines("a: 1", "...", "b: 2");

        // Act: fix with present set to false
        var fixedFile = FixSupport.FixOnly(text, "document-end", RuleFixing.Bool("present", false));

        // Assert: the marker stays, the text is reported as a syntax error, and the engine applied nothing
        Assert.Equal(text, fixedFile.FixedText);
        Assert.Contains(fixedFile.RemainingProblems, problem => problem.RuleId == "syntax");
        Assert.Empty(fixedFile.AppliedFixes);
    }

    /// <summary>
    ///     Validates that a rule that is disabled by a directive, and a document with a syntax error, are not
    ///     changed.
    /// </summary>
    [Theory]
    [InlineData("# yamllint disable rule:document-end\na: 1\n")]
    [InlineData("a: [1, 2\n")]
    public void DocumentEndRule_Fix_DisabledOrSyntaxError_LeavesTheTextUnchanged(string text)
    {
        // Arrange: a document in a disabled region, or one with a syntax error

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "document-end");

        // Assert: unchanged
        Assert.Equal(text, fixedFile.FixedText);
    }
}
