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
///     Unit tests for <see cref="CommasRule"/>.
/// </summary>
/// <remarks>
///     The expected findings are the output of yamllint 1.38 for the same texts. Documents are built from lines
///     where line endings and a missing final line feed matter. Directive comments are applied by the linting
///     engine, not by the rule; the engine tests cover them.
/// </remarks>
public class CommasRuleTests
{
    /// <summary>
    ///     The message for too many spaces before a comma.
    /// </summary>
    private const string Before = "too many spaces before comma";

    /// <summary>
    ///     The message for too few spaces after a comma.
    /// </summary>
    private const string TooFew = "too few spaces after comma";

    /// <summary>
    ///     The message for too many spaces after a comma.
    /// </summary>
    private const string TooMany = "too many spaces after comma";

    /// <summary>
    ///     Creates the rule from the given options.
    /// </summary>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The creation result.</returns>
    private static RuleCreation Create(params (string Name, OptionValue Value)[] options) =>
        CommasRule.Descriptor.Create(options.ToDictionary(o => o.Name, o => o.Value));

    /// <summary>
    ///     Checks a text with a rule created with the given limits.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="maxBefore">The value of <c>max-spaces-before</c>, or <see langword="null"/> for the default.</param>
    /// <param name="minAfter">The value of <c>min-spaces-after</c>, or <see langword="null"/> for the default.</param>
    /// <param name="maxAfter">The value of <c>max-spaces-after</c>, or <see langword="null"/> for the default.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string text, int? maxBefore = null, int? minAfter = null, int? maxAfter = null)
    {
        var options = new List<(string, OptionValue)>();
        if (maxBefore is not null)
        {
            options.Add(("max-spaces-before", OptionValue.Integer(maxBefore.Value)));
        }

        if (minAfter is not null)
        {
            options.Add(("min-spaces-after", OptionValue.Integer(minAfter.Value)));
        }

        if (maxAfter is not null)
        {
            options.Add(("max-spaces-after", OptionValue.Integer(maxAfter.Value)));
        }

        var rule = Create([.. options]).Rule!;
        return [.. rule.Check(SourceDocument.Create(text))];
    }

    /// <summary>
    ///     Validates that, by default, spaces before a comma are reported at the last space.
    /// </summary>
    [Theory]
    [InlineData("[a , b]\n", 1, 3)]
    [InlineData("[a  , b]\n", 1, 4)]
    [InlineData("{a: 1   , b: 2}\n", 1, 8)]
    [InlineData("[\U0001F600 , b]\n", 1, 3)]
    public void CommasRule_Check_SpacesBeforeComma_ReportsAtLastSpace(string text, int line, int column)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding with the message, at the last space
        Assert.Equal([new RuleFinding(line, column, Before)], findings);
    }

    /// <summary>
    ///     Validates that, by default, a comma without a space after it is reported at the next entry.
    /// </summary>
    [Theory]
    [InlineData("[a,b]\n", 1, 4)]
    [InlineData("{a: 1,b: 2}\n", 1, 7)]
    [InlineData("a: [1,2]", 1, 7)]
    [InlineData("{a,b}\n", 1, 4)]
    [InlineData("[a,]\n", 1, 4)]
    [InlineData("[a,b,\n]\n", 1, 4)]
    public void CommasRule_Check_NoSpaceAfterComma_ReportsAtNextToken(string text, int line, int column)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding with the message, at the first character after the comma
        Assert.Equal([new RuleFinding(line, column, TooFew)], findings);
    }

    /// <summary>
    ///     Validates that, by default, more than one space after a comma is reported at the last space.
    /// </summary>
    [Theory]
    [InlineData("[a,  b]\n", 1, 5)]
    [InlineData("[a,   b]\n", 1, 6)]
    [InlineData("[a,   ]\n", 1, 6)]
    [InlineData("{a: 1,    b: 2}\n", 1, 10)]
    public void CommasRule_Check_SpacesAfterComma_ReportsAtLastSpace(string text, int line, int column)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding with the message, at the last space
        Assert.Equal([new RuleFinding(line, column, TooMany)], findings);
    }

    /// <summary>
    ///     Validates that the spaces before and after a comma are both reported, in column order, and that a
    ///     comma before a closing bracket is checked against the bracket.
    /// </summary>
    [Fact]
    public void CommasRule_Check_BeforeAndAfter_ReportsBothInOrder()
    {
        // Arrange: a comma with a space before and two after, and a comma before a closing bracket
        var text = Yaml.Lines("[a ,  b, ]", "[c  ,]");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: both findings of the first line, then the two of the second
        Assert.Equal(
            [
                new RuleFinding(1, 3, Before),
                new RuleFinding(1, 6, TooMany),
                new RuleFinding(2, 4, Before),
                new RuleFinding(2, 6, TooFew)
            ],
            findings);
    }

    /// <summary>
    ///     Validates that nothing is reported when the neighbor of the comma is on another line.
    /// </summary>
    [Theory]
    [InlineData("[a,\n b]\n")]
    [InlineData("[a, # comment\n b]\n")]
    [InlineData("[a,    # comment\n b]\n")]
    [InlineData("[a,\n\n  b]\n")]
    public void CommasRule_Check_NeighborOnAnotherLine_ReportsNothing(string text)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a comma that starts its line is reported as too many spaces before it, at the last
    ///     character before the comma and never before column 1, whatever the limit is.
    /// </summary>
    [Theory]
    [InlineData("[a\n, b]\n", 0, 2, 1)]
    [InlineData("[a\n , b]\n", 0, 2, 1)]
    [InlineData("[a\n  , b]\n", 0, 2, 2)]
    [InlineData("[a\n   , b]\n", 0, 2, 3)]
    [InlineData("[a\n  , b]\n", 5, 2, 2)]
    [InlineData("[a\r\n  , b]\r\n", 0, 2, 2)]
    [InlineData("[a # comment\n  , b]\n", 0, 2, 2)]
    [InlineData("[a\n\n  , b]\n", 0, 3, 2)]
    [InlineData("[a\n  ,\n  b]\n", 0, 2, 2)]
    [InlineData("[\U0001F600\n  , b]\n", 0, 2, 2)]
    public void CommasRule_Check_CommaStartsLine_ReportsTooManySpacesBefore(string text, int limit, int line, int column)
    {
        // Arrange: a comma that is the first thing on its line

        // Act: check with the limit
        var findings = Check(text, maxBefore: limit);

        // Assert: one finding at the last character before the comma, at column 1 for a comma in column 1 or 2
        Assert.Equal([new RuleFinding(line, column, Before)], findings);
    }

    /// <summary>
    ///     Validates that a comma that starts its line is not reported when the check before commas is off.
    /// </summary>
    [Fact]
    public void CommasRule_Check_CommaStartsLineAndLimitMinusOne_ReportsNothing()
    {
        // Arrange: a comma that is the first thing on its line
        var text = Yaml.Lines("[a", "  , b]");

        // Act: check with the check before a comma off
        var findings = Check(text, maxBefore: -1);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the commas of nested collections and of every kind of entry are checked.
    /// </summary>
    [Fact]
    public void CommasRule_Check_NestedCollections_ChecksEveryComma()
    {
        // Arrange: nested flow collections without spaces after their commas
        var text = Yaml.Lines("- [[a,b],[c,d]]", "- {c: d,e: f}", "- [&x a,!!str b,*x]");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: every comma is reported at the entry after it
        Assert.Equal(
            [
                new RuleFinding(1, 7, TooFew),
                new RuleFinding(1, 10, TooFew),
                new RuleFinding(1, 13, TooFew),
                new RuleFinding(2, 9, TooFew),
                new RuleFinding(3, 9, TooFew),
                new RuleFinding(3, 17, TooFew)
            ],
            findings);
    }

    /// <summary>
    ///     Validates that text that complies, with or without commas, is not reported.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("# only a comment\n")]
    [InlineData("a: 1\n")]
    [InlineData("[a, b, c]\n")]
    [InlineData("{a: 1, b: 2}\n")]
    [InlineData("[a, ]\n")]
    [InlineData("a: \"x,  y\"\n")]
    [InlineData("a: x,  y\n")]
    public void CommasRule_Check_Compliant_ReportsNothing(string text)
    {
        // Arrange: the text under test

        // Act: check with the defaults, and with the default limits given explicitly
        var byDefault = Check(text);
        var explicitly = Check(text, maxBefore: 0, minAfter: 1, maxAfter: 1);

        // Assert: nothing is reported either way
        Assert.Empty(byDefault);
        Assert.Empty(explicitly);
    }

    /// <summary>
    ///     Validates the limit before a comma: the option sets it, and a gap equal to it is accepted.
    /// </summary>
    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(0, 0, 0)]
    [InlineData(1, 1, 0)]
    [InlineData(1, 2, 1)]
    [InlineData(2, 2, 0)]
    [InlineData(2, 3, 1)]
    [InlineData(-1, 9, 0)]
    public void CommasRule_Check_MaxSpacesBefore_SetsTheLimit(int limit, int spaces, int expected)
    {
        // Arrange: an entry with the given number of spaces before its comma
        var text = "[a" + Yaml.Spaces(spaces) + ", b]\n";

        // Act: check with the limit
        var findings = Check(text, maxBefore: limit);

        // Assert: reported only when the spaces exceed the limit, at the last space
        Assert.Equal(expected, findings.Count);
        Assert.All(findings, f => Assert.Equal(new RuleFinding(1, 2 + spaces, Before), f));
    }

    /// <summary>
    ///     Validates the lower limit after a comma: the option sets it, and a gap equal to it is accepted.
    /// </summary>
    [Theory]
    [InlineData(1, 0, 1)]
    [InlineData(1, 1, 0)]
    [InlineData(2, 1, 1)]
    [InlineData(2, 2, 0)]
    [InlineData(0, 0, 0)]
    [InlineData(-1, 0, 0)]
    public void CommasRule_Check_MinSpacesAfter_SetsTheLimit(int limit, int spaces, int expected)
    {
        // Arrange: an entry with the given number of spaces after the comma; the upper limit is off
        var text = "[a," + Yaml.Spaces(spaces) + "b]\n";

        // Act: check with the limit
        var findings = Check(text, minAfter: limit, maxAfter: -1);

        // Assert: reported only when there are fewer spaces than the limit, at the next entry
        Assert.Equal(expected, findings.Count);
        Assert.All(findings, f => Assert.Equal(new RuleFinding(1, 4 + spaces, TooFew), f));
    }

    /// <summary>
    ///     Validates the upper limit after a comma: the option sets it, and a gap equal to it is accepted.
    /// </summary>
    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(0, 0, 0)]
    [InlineData(1, 1, 0)]
    [InlineData(1, 2, 1)]
    [InlineData(3, 3, 0)]
    [InlineData(3, 4, 1)]
    [InlineData(-1, 9, 0)]
    public void CommasRule_Check_MaxSpacesAfter_SetsTheLimit(int limit, int spaces, int expected)
    {
        // Arrange: an entry with the given number of spaces after the comma; the lower limit is off
        var text = "[a," + Yaml.Spaces(spaces) + "b]\n";

        // Act: check with the limit
        var findings = Check(text, minAfter: -1, maxAfter: limit);

        // Assert: reported only when the spaces exceed the limit, at the last space
        Assert.Equal(expected, findings.Count);
        Assert.All(findings, f => Assert.Equal(new RuleFinding(1, 3 + spaces, TooMany), f));
    }

    /// <summary>
    ///     Validates that -1 switches off one check and leaves the others on.
    /// </summary>
    [Theory]
    [InlineData(null, null, null, new[] { Before, TooFew, TooMany })]
    [InlineData(-1, null, null, new[] { TooFew, TooMany })]
    [InlineData(null, -1, null, new[] { Before, TooMany })]
    [InlineData(null, null, -1, new[] { Before, TooFew })]
    public void CommasRule_Check_MinusOne_SwitchesOffOnlyThatCheck(int? maxBefore, int? minAfter, int? maxAfter, string[] expected)
    {
        // Arrange: a text that violates each limit once: spaces before the first comma, none after it, and two
        // after the second comma
        var text = Yaml.Lines("[a   ,b,  c]");

        // Act: check with the given limits
        var findings = Check(text, maxBefore, minAfter, maxAfter);

        // Assert: the checks that are not off report, in column order
        Assert.Equal(expected, findings.Select(f => f.Message));
    }

    /// <summary>
    ///     Validates that -1 for every option reports nothing.
    /// </summary>
    [Fact]
    public void CommasRule_Check_AllMinusOne_ReportsNothing()
    {
        // Arrange: spaces everywhere
        var text = Yaml.Lines("[a   ,b,       c]");

        // Act: check with every limit off
        var findings = Check(text, maxBefore: -1, minAfter: -1, maxAfter: -1);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that carriage return line feed endings give the same findings as line feed endings.
    /// </summary>
    [Fact]
    public void CommasRule_Check_CrlfAndLf_GiveSameFindings()
    {
        // Arrange: the same lines with both line endings
        string[] lines = ["[a ,b,  c]", "{d: 1,e: 2}"];

        // Act: check both
        var lf = Check(Yaml.Lines(lines));
        var crlf = Check(Yaml.LinesCrlf(lines));

        // Assert: the same four findings
        Assert.Equal(lf, crlf);
        Assert.Equal(4, lf.Count);
    }

    /// <summary>
    ///     Validates that a text without a final line break is checked like one with it.
    /// </summary>
    [Fact]
    public void CommasRule_Check_NoFinalLineBreak_ReportsLikeWithOne()
    {
        // Arrange: a flow sequence without a final line feed
        var text = Yaml.LinesWithoutFinalNewline("[a ,b]");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: both findings are reported
        Assert.Equal([new RuleFinding(1, 3, Before), new RuleFinding(1, 5, TooFew)], findings);
    }

    /// <summary>
    ///     Validates that the columns count code points, so that characters outside the Basic Multilingual Plane
    ///     do not shift a finding.
    /// </summary>
    [Fact]
    public void CommasRule_Check_AstralCharacterBeforeComma_ReportsCodePointColumn()
    {
        // Arrange: an entry that is one astral character, followed by a comma without a space after it
        var text = Yaml.Lines("[\U0001F600,b]");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the column counts the astral character once
        Assert.Equal([new RuleFinding(1, 4, TooFew)], findings);
    }

    /// <summary>
    ///     Validates that every document of a stream is checked.
    /// </summary>
    [Fact]
    public void CommasRule_Check_SeveralDocuments_ChecksEachOne()
    {
        // Arrange: two documents with a violation each
        var text = Yaml.Lines("---", "[a,b]", "...", "---", "[c ,d]");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: all three are reported, in order
        Assert.Equal(
            [new RuleFinding(2, 4, TooFew), new RuleFinding(5, 3, Before), new RuleFinding(5, 5, TooFew)],
            findings);
    }

    /// <summary>
    ///     Validates that a syntax error does not stop the rule from checking the text before the error.
    /// </summary>
    [Fact]
    public void CommasRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError()
    {
        // Arrange: a first line with a comma without a space after it, and a quoted scalar that is never closed
        var text = Yaml.Lines("a: [1,2]", "b: 'x");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the finding before the error is reported
        Assert.Equal([new RuleFinding(1, 7, TooFew)], findings);
    }

    /// <summary>
    ///     Validates that a failure before any token was settled leaves nothing to check and does not throw.
    /// </summary>
    [Theory]
    [InlineData("'x\n")]
    [InlineData("[a,b, 'x\n")]
    public void CommasRule_Check_FailureBeforeContent_ReportsNothing(string text)
    {
        // Arrange: a text on which the scanner fails before it has settled the first tokens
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
    public void CommasRule_Create_NoOptions_CreatesRuleWithId()
    {
        // Arrange: no options

        // Act: create the rule
        var creation = Create();

        // Assert: a rule with the identifier and no problems
        Assert.Empty(creation.Problems);
        Assert.Equal("commas", Assert.IsType<CommasRule>(creation.Rule).Id);
        Assert.Equal("commas", CommasRule.Descriptor.Id);
    }

    /// <summary>
    ///     Validates that the defaults are 0 before a comma and exactly 1 after it.
    /// </summary>
    [Fact]
    public void CommasRule_Check_NoOptions_UsesDefaultLimits()
    {
        // Arrange: one space after each comma is within the limits, one before and none or two after are not
        var within = Yaml.Lines("[a, b]");
        var over = Yaml.Lines("[a ,b]", "[c,  d]");

        // Act: check both with the defaults
        var withinFindings = Check(within);
        var overFindings = Check(over);

        // Assert: the text within the limits is clean, and each text over a limit is reported
        Assert.Empty(withinFindings);
        Assert.Equal(
            [new RuleFinding(1, 3, Before), new RuleFinding(1, 5, TooFew), new RuleFinding(2, 5, TooMany)],
            overFindings);
    }

    /// <summary>
    ///     Validates that a value of the wrong kind is reported with the option name and that no rule is created.
    /// </summary>
    [Theory]
    [InlineData("max-spaces-before", "boolean")]
    [InlineData("max-spaces-before", "text")]
    [InlineData("max-spaces-before", "quoted")]
    [InlineData("max-spaces-before", "list")]
    [InlineData("min-spaces-after", "boolean")]
    [InlineData("min-spaces-after", "text")]
    [InlineData("min-spaces-after", "quoted")]
    [InlineData("min-spaces-after", "list")]
    [InlineData("max-spaces-after", "boolean")]
    [InlineData("max-spaces-after", "text")]
    [InlineData("max-spaces-after", "quoted")]
    [InlineData("max-spaces-after", "list")]
    public void CommasRule_Create_LimitOfWrongKind_ReportsOptionProblem(string option, string kind)
    {
        // Arrange: a value that is not a whole number
        OptionValue value = kind switch
        {
            "boolean" => OptionValue.Boolean(true),
            "text" => OptionValue.Text("many"),
            "quoted" => OptionValue.Text("1"),
            _ => OptionValue.List(["1"])
        };

        // Act: create the rule
        var creation = Create((option, value));

        // Assert: no rule, and one problem that names the option and what is accepted
        Assert.Null(creation.Rule);
        var problem = Assert.Single(creation.Problems);
        Assert.Equal(option, problem.OptionName);
        Assert.Equal($"option \"{option}\" must be a whole number at least -1", problem.Message);
    }

    /// <summary>
    ///     Validates that a limit below -1 is rejected and that -1 and larger limits are accepted.
    /// </summary>
    [Theory]
    [InlineData("max-spaces-before", -2, false)]
    [InlineData("max-spaces-before", -1, true)]
    [InlineData("max-spaces-before", int.MaxValue, true)]
    [InlineData("min-spaces-after", -2, false)]
    [InlineData("min-spaces-after", -1, true)]
    [InlineData("min-spaces-after", int.MaxValue, true)]
    [InlineData("max-spaces-after", -2, false)]
    [InlineData("max-spaces-after", -1, true)]
    [InlineData("max-spaces-after", int.MaxValue, true)]
    public void CommasRule_Create_LimitRange_RejectsBelowMinusOne(string option, int value, bool accepted)
    {
        // Arrange: a whole number at, below, or above the lower bound

        // Act: create the rule
        var creation = Create((option, OptionValue.Integer(value)));

        // Assert: accepted from -1, otherwise a problem that names the option
        if (accepted)
        {
            Assert.Empty(creation.Problems);
            Assert.NotNull(creation.Rule);
        }
        else
        {
            Assert.Null(creation.Rule);
            Assert.Equal(option, Assert.Single(creation.Problems).OptionName);
        }
    }

    /// <summary>
    ///     Validates that an unknown option is reported together with an invalid one.
    /// </summary>
    [Fact]
    public void CommasRule_Create_UnknownAndInvalidOptions_AreReportedTogether()
    {
        // Arrange: an unknown option and an invalid value
        var creation = Create(("max-spaces-inside", OptionValue.Integer(1)), ("min-spaces-after", OptionValue.Integer(-5)));

        // Act and assert: no rule, and both options are named
        Assert.Null(creation.Rule);
        Assert.Equal(["max-spaces-inside", "min-spaces-after"], creation.Problems.Select(p => p.OptionName).Order(StringComparer.Ordinal));
        Assert.Contains(
            "the allowed options are: max-spaces-before, min-spaces-after, max-spaces-after",
            creation.Problems.First(p => p.OptionName == "max-spaces-inside").Message);
    }

    /// <summary>
    ///     Validates that a null document is rejected when the rule is called, not when the findings are read.
    /// </summary>
    [Fact]
    public void CommasRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: a rule with the defaults
        var rule = Create().Rule!;

        // Act and assert: the call throws without enumerating the result
        var exception = Assert.Throws<ArgumentNullException>(() => rule.Check(null!));
        Assert.Equal("document", exception.ParamName);
    }

    /// <summary>
    ///     Analyzes a text with a rule created with the given options.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="options">The options.</param>
    /// <returns>The fixes.</returns>
    private static List<RuleFix> Analyze(string text, params (string Name, OptionValue Value)[] options) =>
        RuleFixing.Analyze(CommasRule.Descriptor, text, options);

    /// <summary>
    ///     Validates that the gap before a comma is deleted and a missing space after it is inserted, with exact
    ///     edits.
    /// </summary>
    [Theory]
    [InlineData("[a , b]\n", Before, 2, 3, "")]
    [InlineData("[a   , b]\n", Before, 2, 5, "")]
    [InlineData("[a,b]\n", TooFew, 3, 3, " ")]
    [InlineData("[a,   b]\n", TooMany, 3, 6, " ")]
    [InlineData("[a,\t\tb]\n", TooMany, 3, 5, " ")]
    [InlineData("{a: 1 , b: 2}\n", Before, 5, 6, "")]
    public void CommasRule_Analyze_GapOutsideTheLimits_ReplacesTheGapByTheAllowedSpaces(string text, string message, int start, int end, string replacement)
    {
        // Arrange: one comma with a gap that violates the defaults of zero before and one to one after

        // Act: analyze with the defaults
        var fix = Assert.Single(Analyze(text));

        // Assert: the message and the one edit that replaces the gap
        Assert.Equal(message, fix.Finding.Message);
        Assert.Equal([TextEdit.Replace(start, end, replacement)], fix.Edits);
    }

    /// <summary>
    ///     Validates that the limits are the options and that minus one switches a limit off.
    /// </summary>
    [Theory]
    [InlineData("[a ,b]\n", 1, 1, 1, "[a , b]\n")]
    [InlineData("[a   ,b]\n", 2, 1, 1, "[a  , b]\n")]
    [InlineData("[a,b]\n", 0, 3, 3, "[a,   b]\n")]
    [InlineData("[a,  b]\n", 0, 3, 5, "[a,   b]\n")]
    [InlineData("[a,       b]\n", 0, 1, 3, "[a,   b]\n")]
    [InlineData("[a,b]\n", 0, 0, 0, "[a,b]\n")]
    [InlineData("[a, b]\n", 0, 0, 0, "[a,b]\n")]
    [InlineData("[a ,b]\n", -1, -1, -1, "[a ,b]\n")]
    [InlineData("[a   ,   b]\n", -1, -1, 1, "[a   , b]\n")]
    [InlineData("[a   ,   b]\n", 0, -1, -1, "[a,   b]\n")]
    [InlineData("[a   ,b]\n", 0, 2, -1, "[a,  b]\n")]
    public void CommasRule_Analyze_Options_SetTheTargetGaps(string text, int maxBefore, int minAfter, int maxAfter, string expected)
    {
        // Arrange: the text under test

        // Act: analyze with the limits
        var fixes = Analyze(text, RuleFixing.Int("max-spaces-before", maxBefore), RuleFixing.Int("min-spaces-after", minAfter), RuleFixing.Int("max-spaces-after", maxAfter));

        // Assert: the text after the edits
        Assert.Equal(expected, RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that a comma that starts its line moves to the end of the entry before it: one finding with
    ///     the insertion and the deletion as the edits of one fix.
    /// </summary>
    [Fact]
    public void CommasRule_Analyze_CommaStartsLine_MovesToTheEndOfThePreviousEntry()
    {
        // Arrange: a flow sequence in which the second entry starts with the comma
        const string text = "[a\n , b]\n";

        // Act: analyze with the defaults
        var fix = Assert.Single(Analyze(text));

        // Assert: one fix with the insertion after "a" and the deletion of the comma
        Assert.Equal(new RuleFinding(2, 1, Before), fix.Finding);
        Assert.Equal([TextEdit.Insert(2, ","), TextEdit.Delete(4, 5)], fix.Edits);
        Assert.Equal("[a,\n  b]\n", RuleFixing.Apply(text, [fix]));
    }

    /// <summary>
    ///     Validates that a comma that starts its line is moved in front of a comment that follows the entry before
    ///     it, so that the comment is not lost into the comma.
    /// </summary>
    [Theory]
    [InlineData("[a # c\n , b]\n", "[a, # c\n  b]\n")]
    [InlineData("{a: 1 # c\n, b: 2}\n", "{a: 1, # c\n b: 2}\n")]
    [InlineData("[a\n# c\n , b]\n", "[a,\n# c\n  b]\n")]
    [InlineData("[a,\n b\n , c]\n", "[a,\n b,\n  c]\n")]
    [InlineData("[a\r\n , b]\r\n", "[a,\r\n  b]\r\n")]
    public void CommasRule_Analyze_CommaStartsLineWithComment_StaysBeforeTheComment(string text, string expected)
    {
        // Arrange: a comma that starts a line, with a comment on the line of the previous entry or between

        // Act: analyze with the defaults
        var fixes = Analyze(text);

        // Assert: the comma is at the end of the previous entry
        Assert.Equal(expected, RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that a comma that starts its line is not reported when the limit before the comma is off, and
    ///     that its gap after is still evaluated.
    /// </summary>
    [Fact]
    public void CommasRule_Analyze_CommaStartsLineAndBeforeOff_OnlyTheGapAfterIsChecked()
    {
        // Arrange: a comma at the start of a line followed by two spaces
        const string text = "[a\n,  b]\n";

        // Act: analyze with the limit before switched off
        var fixes = Analyze(text, RuleFixing.Int("max-spaces-before", -1));

        // Assert: the gap after is reduced, and the comma stays where it is
        Assert.Equal("[a\n, b]\n", RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that a comma that complies, a comma at the end of a line, and commas in scalars have no fix.
    /// </summary>
    [Theory]
    [InlineData("[a, b]\n")]
    [InlineData("[a,\n b]\n")]
    [InlineData("[a,   # c\n b]\n")]
    [InlineData("['a ,  b', c]\n")]
    [InlineData("a: x ,  y\n")]
    [InlineData("{a: 1, b: 2}\n")]
    [InlineData("")]
    public void CommasRule_Analyze_NothingToFix_ReturnsNoFixes(string text)
    {
        // Arrange: commas whose gaps are within the defaults or that are not flow entries

        // Act: analyze with the defaults
        var fixes = Analyze(text);

        // Assert: nothing
        Assert.Empty(fixes);
    }

    /// <summary>
    ///     Validates that the edits are at UTF-16 offsets when the entries contain surrogate pairs.
    /// </summary>
    [Fact]
    public void CommasRule_Analyze_SurrogatePairEntries_UseUtf16Offsets()
    {
        // Arrange: entries outside the basic plane around a wide gap
        const string text = "[\U0001F600 ,\U0001F600]\n";

        // Act: analyze
        var fixes = Analyze(text);

        // Assert: the gap before the comma is deleted and a space after it is inserted
        Assert.Equal("[\U0001F600, \U0001F600]\n", RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates the contract of a fixable rule: layout phase, no relaxation, and null arguments rejected.
    /// </summary>
    [Fact]
    public void CommasRule_Analyze_Contract_PhaseRelaxationAndNullArguments()
    {
        // Arrange: the rule and a document
        var rule = RuleFixing.Create(CommasRule.Descriptor);
        var document = SourceDocument.Create("a: 1\n");

        // Act and assert: phase, relaxation, and the named null arguments
        Assert.Equal(FixPhase.Layout, rule.Phase);
        Assert.Equal(DataRelaxation.None, rule.Relaxation);
        Assert.Equal(RuleFixability.Full, CommasRule.Descriptor.Fixability);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Analyze(null!, FixContext.Default)).ParamName);
        Assert.Equal("context", Assert.Throws<ArgumentNullException>(() => rule.Analyze(document, null!)).ParamName);
    }

    /// <summary>
    ///     Validates that a comma that touches the closing bracket or brace is deleted by its fix, which does not
    ///     change what the collection loads to, instead of getting a space that the rules for braces and brackets
    ///     would not accept.
    /// </summary>
    [Theory]
    [InlineData("[a, b,]\n", 5, 6)]
    [InlineData("{a: 1,}\n", 5, 6)]
    [InlineData("a: [x, y,]\n", 8, 9)]
    public void CommasRule_Analyze_TrailingCommaBeforeClosingToken_IsDeleted(string text, int start, int end)
    {
        // Arrange: a collection whose last comma is directly followed by the closing token

        // Act: analyze with the defaults
        var fix = Assert.Single(Analyze(text));

        // Assert: the finding is too few spaces after the comma, and the edit deletes the comma
        Assert.Equal("too few spaces after comma", fix.Finding.Message);
        Assert.Equal([TextEdit.Delete(start, end)], fix.Edits);
    }

    /// <summary>
    ///     Validates that a comma that is not trailing gets the missing space as before.
    /// </summary>
    [Fact]
    public void CommasRule_Analyze_CommaBeforeAnEntry_GetsTheMissingSpace()
    {
        // Arrange: a comma that is followed by an entry without a space
        const string text = "[a,b]\n";

        // Act: analyze with the defaults
        var fix = Assert.Single(Analyze(text));

        // Assert: the edit inserts the space by replacing the empty gap
        Assert.Equal([TextEdit.Replace(3, 3, " ")], fix.Edits);
    }

    /// <summary>
    ///     Validates that the fix repairs the spacing around commas end to end.
    /// </summary>
    [Theory]
    [InlineData("[a , b]\n", "[a, b]\n")]
    [InlineData("[a,b]\n", "[a, b]\n")]
    [InlineData("[a ,   b ,c]\n", "[a, b, c]\n")]
    [InlineData("{a: 1 ,b: 2}\n", "{a: 1, b: 2}\n")]
    [InlineData("a: [1 ,2]\r\nb: [3 ,4]\r\n", "a: [1, 2]\r\nb: [3, 4]\r\n")]
    [InlineData("a: [1 ,2]\n---\nb: {c: 3 ,d: 4}\n", "a: [1, 2]\n---\nb: {c: 3, d: 4}\n")]
    [InlineData("[[1 ,2],[3 ,4]]\n", "[[1, 2], [3, 4]]\n")]
    [InlineData("{a: [1 ,2],b: {c: 3 ,d: 4}}\n", "{a: [1, 2], b: {c: 3, d: 4}}\n")]
    [InlineData("[a\n , b\n , c]\n", "[a,\n  b,\n  c]\n")]
    [InlineData("[a # first\n , b # second\n , c]\n", "[a, # first\n  b, # second\n  c]\n")]
    [InlineData("a: ['x ,y' ,z]\n", "a: ['x ,y', z]\n")]
    [InlineData("a: x ,y\n", "a: x ,y\n")]
    [InlineData("a: [x, y,]\n", "a: [x, y]\n")]
    [InlineData("a: {x: 1, y: 2,}\n", "a: {x: 1, y: 2}\n")]
    [InlineData("a: [x ,y ,]\n", "a: [x, y]\n")]
    [InlineData("a: [x, y,\n]\n", "a: [x, y,\n]\n")]
    [InlineData("a: [x, y, ]\n", "a: [x, y, ]\n")]
    [InlineData("", "")]
    public void CommasRule_Fix_Spacing_IsRepaired(string text, string expected)
    {
        // Arrange: flow sequences and mappings, nested and multi-line, in several documents

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(text, "commas");

        // Assert: the spacing is as allowed, and nothing remains
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
        Assert.Empty(fixedFile.RefusedFixes);
    }

    /// <summary>
    ///     Validates that the options are honored by the fix end to end.
    /// </summary>
    [Theory]
    [InlineData("[a ,b]\n", 1, 2, 2, "[a ,  b]\n")]
    [InlineData("[a,b]\n", 0, 1, 1, "[a, b]\n")]
    [InlineData("[a,  b]\n", 0, 0, 0, "[a,b]\n")]
    [InlineData("[a   ,   b]\n", -1, -1, -1, "[a   ,   b]\n")]
    public void CommasRule_Fix_Options_AreHonored(string text, int maxBefore, int minAfter, int maxAfter, string expected)
    {
        // Arrange: the text under test

        // Act: fix with the limits
        var fixedFile = FixSupport.FixOnly(
            text,
            "commas",
            RuleFixing.Int("max-spaces-before", maxBefore),
            RuleFixing.Int("min-spaces-after", minAfter),
            RuleFixing.Int("max-spaces-after", maxAfter));

        // Assert: the expected text
        Assert.Equal(expected, fixedFile.FixedText);
    }

    /// <summary>
    ///     Validates that a rule disabled by a directive and a document with a syntax error are not changed.
    /// </summary>
    [Theory]
    [InlineData("# yamllint disable rule:commas\na: [1 ,2]\n")]
    [InlineData("a: [1 ,2\n")]
    public void CommasRule_Fix_DisabledOrSyntaxError_LeavesTheTextUnchanged(string text)
    {
        // Arrange: a region where the rule is disabled, or a syntax error

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "commas");

        // Assert: unchanged
        Assert.Equal(text, fixedFile.FixedText);
    }
}
