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
///     Unit tests for <see cref="DocumentStartRule"/>.
/// </summary>
/// <remarks>
///     The expected findings are the output of yamllint 1.38 for the same texts. Documents are built from lines
///     so that line endings and a missing final line feed are explicit. Directive comments are applied by the
///     linting engine, not by the rule; the engine tests cover them.
/// </remarks>
public class DocumentStartRuleTests
{
    /// <summary>
    ///     The message that the rule reports when the marker is missing.
    /// </summary>
    private const string Missing = "missing document start \"---\"";

    /// <summary>
    ///     The message that the rule reports when the marker is present but forbidden.
    /// </summary>
    private const string Forbidden = "found forbidden document start \"---\"";

    /// <summary>
    ///     Creates the rule from the given options.
    /// </summary>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The creation result.</returns>
    private static RuleCreation Create(params (string Name, OptionValue Value)[] options) =>
        DocumentStartRule.Descriptor.Create(options.ToDictionary(o => o.Name, o => o.Value));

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
    ///     Reduces findings to line and column.
    /// </summary>
    /// <param name="findings">The findings.</param>
    /// <returns>The positions.</returns>
    private static List<(int Line, int Column)> Positions(IEnumerable<RuleFinding> findings) =>
        [.. findings.Select(f => (f.Line, f.Column))];

    /// <summary>
    ///     Validates that, by default, a document without the marker is reported at column 1 of its first line.
    /// </summary>
    [Fact]
    public void DocumentStartRule_Check_NoOptions_RequiresMarkerAndReportsFirstContentLine()
    {
        // Arrange: a mapping without a marker
        var text = Yaml.Lines("a: 1", "b: 2");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding at line 1, column 1
        Assert.Equal([new RuleFinding(1, 1, Missing)], findings);
    }

    /// <summary>
    ///     Validates that a document that has the marker, in any of its forms, is not reported.
    /// </summary>
    [Theory]
    [InlineData("---\na: 1\n")]
    [InlineData("---\n")]
    [InlineData("--- a\n")]
    [InlineData("--- |\n  text\n")]
    [InlineData("--- !!map\na: 1\n")]
    [InlineData("--- &x\na: 1\n")]
    [InlineData("---\n- a\n")]
    [InlineData("%YAML 1.2\n---\na\n")]
    [InlineData("# comment\n---\na: 1\n")]
    public void DocumentStartRule_Check_MarkerPresent_ReportsNothing(string text)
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
    [InlineData("\n\n")]
    [InlineData("# only a comment\n")]
    [InlineData("# one\n# two")]
    public void DocumentStartRule_Check_NoContent_ReportsNothing(string text)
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
    ///     Validates that the finding is on the line of the first token, after comments and blank lines.
    /// </summary>
    [Fact]
    public void DocumentStartRule_Check_CommentsAndBlankLinesFirst_ReportsLineOfFirstToken()
    {
        // Arrange: a comment and a blank line before the content
        var text = Yaml.Lines("# comment", string.Empty, "a: 1");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the finding is on line 3
        Assert.Equal([(3, 1)], Positions(findings));
    }

    /// <summary>
    ///     Validates that every kind of first token is reported, in block and flow style.
    /// </summary>
    [Theory]
    [InlineData("a: 1\n")]
    [InlineData("[a, b]\n")]
    [InlineData("{a: 1}\n")]
    [InlineData("- a\n")]
    [InlineData("'x'\n")]
    [InlineData("\"x\"\n")]
    [InlineData("a: |\n  text\n")]
    [InlineData("? a\n: b\n")]
    [InlineData("!!str a\n")]
    [InlineData("&x a\n")]
    public void DocumentStartRule_Check_AnyFirstToken_ReportsMissingMarker(string text)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding at line 1, column 1
        Assert.Equal([new RuleFinding(1, 1, Missing)], findings);
    }

    /// <summary>
    ///     Validates that a document that follows a document end marker needs its own start marker.
    /// </summary>
    [Theory]
    [InlineData("---\na: 1\n...\nb: 2\n", 4)]
    [InlineData("---\na: 1\n...\n\n# c\nb: 2\n", 6)]
    public void DocumentStartRule_Check_DocumentAfterDocumentEnd_ReportsItsFirstLine(string text, int line)
    {
        // Arrange: a second document that has no start marker

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the finding is on the first line of the second document
        Assert.Equal([new RuleFinding(line, 1, Missing)], findings);
    }

    /// <summary>
    ///     Validates that a document end marker that follows another one is itself reported.
    /// </summary>
    [Fact]
    public void DocumentStartRule_Check_DocumentEndAfterDocumentEnd_IsReported()
    {
        // Arrange: two document end markers in a row
        var text = Yaml.Lines("---", "a: 1", "...", "...");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the second marker is reported
        Assert.Equal([new RuleFinding(4, 1, Missing)], findings);
    }

    /// <summary>
    ///     Validates the documents of a stream: only the documents without a marker are reported.
    /// </summary>
    [Theory]
    [InlineData("---\na: 1\n---\nb: 2\n", new int[0])]
    [InlineData("a: 1\n---\nb: 2\n", new[] { 1 })]
    [InlineData("---\na: 1\n...\n---\nb: 2\n...\n", new int[0])]
    [InlineData("---\n- a\n- b\n---\n- c\n", new int[0])]
    public void DocumentStartRule_Check_SeveralDocuments_ReportsOnlyThoseWithoutMarker(string text, int[] lines)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding at column 1 of each expected line
        Assert.Equal(lines.Select(l => (l, 1)), Positions(findings));
    }

    /// <summary>
    ///     Validates that, with the option turned off, each marker is reported at its own position.
    /// </summary>
    [Theory]
    [InlineData("---\na: 1\n", new[] { 1 })]
    [InlineData("--- a\n", new[] { 1 })]
    [InlineData("---\na: 1\n---\nb: 2\n", new[] { 1, 3 })]
    [InlineData("%YAML 1.2\n---\na: 1\n", new[] { 2 })]
    [InlineData("a: 1\n---\nb: 2\n", new[] { 2 })]
    [InlineData("a: 1\n", new int[0])]
    [InlineData("", new int[0])]
    [InlineData("# only a comment\n", new int[0])]
    [InlineData("---\na: 1\n...\n---\nb: 2\n...\n", new[] { 1, 4 })]
    public void DocumentStartRule_Check_PresentFalse_ReportsEachMarker(string text, int[] lines)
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
    public void DocumentStartRule_Check_PresentTrue_BehavesAsDefault()
    {
        // Arrange: a document without a marker
        var text = Yaml.Lines("a: 1");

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
    public void DocumentStartRule_Check_CrlfAndLf_GiveSameFindings(bool present)
    {
        // Arrange: a document without a marker and one with markers, in both line endings
        string[][] documents = [["# c", "a: 1", "b: 2"], ["---", "a: 1", "---", "b: 2"]];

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
    ///     Validates that a text without a final line break is checked like one with it.
    /// </summary>
    [Fact]
    public void DocumentStartRule_Check_NoFinalLineBreak_ReportsLikeWithOne()
    {
        // Arrange: a document without a marker and without a final line feed
        var text = Yaml.LinesWithoutFinalNewline("a: 1", "b: 2");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the same finding as with a final line feed
        Assert.Equal([new RuleFinding(1, 1, Missing)], findings);
    }

    /// <summary>
    ///     Validates that the finding is at column 1 after a character outside the Basic Multilingual Plane.
    /// </summary>
    [Fact]
    public void DocumentStartRule_Check_AstralCharacterInComment_ReportsLineOfContent()
    {
        // Arrange: a comment with an astral character before the content
        var text = Yaml.Lines("# \U0001F600", "a: 1");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the finding is on line 2, column 1
        Assert.Equal([new RuleFinding(2, 1, Missing)], findings);
    }

    /// <summary>
    ///     Validates that a syntax error does not stop the rule from checking the text before the error.
    /// </summary>
    [Fact]
    public void DocumentStartRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError()
    {
        // Arrange: a document without a marker, whose last line has a quoted scalar that is never closed
        var text = Yaml.Lines("a: 1", "b: 'x");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the missing marker is reported
        Assert.Equal([new RuleFinding(1, 1, Missing)], findings);
    }

    /// <summary>
    ///     Validates that a failure before any content leaves nothing to check and does not throw.
    /// </summary>
    [Theory]
    [InlineData("'x\n")]
    [InlineData("# c\n'x\n")]
    public void DocumentStartRule_Check_FailureBeforeContent_ReportsNothing(string text)
    {
        // Arrange: a text on which the scanner fails before it has settled the first token
        Assert.NotNull(SourceDocument.Create(text).Tokens.Failure);

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported and nothing is thrown
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the option defaults are accepted and that the rule has its identifier.
    /// </summary>
    [Fact]
    public void DocumentStartRule_Create_NoOptions_CreatesRuleWithId()
    {
        // Arrange: no options

        // Act: create the rule
        var creation = Create();

        // Assert: a rule with the identifier and no problems
        Assert.Empty(creation.Problems);
        Assert.Equal("document-start", Assert.IsType<DocumentStartRule>(creation.Rule).Id);
        Assert.Equal("document-start", DocumentStartRule.Descriptor.Id);
    }

    /// <summary>
    ///     Validates that a value of the wrong kind is reported with the option name and that no rule is created.
    /// </summary>
    [Theory]
    [InlineData("integer")]
    [InlineData("text")]
    [InlineData("quoted")]
    [InlineData("list")]
    public void DocumentStartRule_Create_PresentOfWrongKind_ReportsOptionProblem(string kind)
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
    public void DocumentStartRule_Create_UnknownAndInvalidOptions_AreReportedTogether()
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
    public void DocumentStartRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: a rule with the defaults
        var rule = Create().Rule!;

        // Act and assert: the call throws without enumerating the result
        var exception = Assert.Throws<ArgumentNullException>(() => rule.Check(null!));
        Assert.Equal("document", exception.ParamName);
    }
}
