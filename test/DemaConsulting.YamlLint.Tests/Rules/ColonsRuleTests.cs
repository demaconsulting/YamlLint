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
///     Unit tests for <see cref="ColonsRule"/>.
/// </summary>
/// <remarks>
///     The expected findings are the output of yamllint 1.38 for the same texts. Documents are built from lines
///     where line endings and a missing final line feed matter. Directive comments are applied by the linting
///     engine, not by the rule; the engine tests cover them.
/// </remarks>
public class ColonsRuleTests
{
    /// <summary>
    ///     The message for too many spaces before a colon.
    /// </summary>
    private const string Before = "too many spaces before colon";

    /// <summary>
    ///     The message for too many spaces after a colon.
    /// </summary>
    private const string After = "too many spaces after colon";

    /// <summary>
    ///     The message for too many spaces after the question mark of an explicit key.
    /// </summary>
    private const string QuestionMark = "too many spaces after question mark";

    /// <summary>
    ///     Creates the rule from the given options.
    /// </summary>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The creation result.</returns>
    private static RuleCreation Create(params (string Name, OptionValue Value)[] options) =>
        ColonsRule.Descriptor.Create(options.ToDictionary(o => o.Name, o => o.Value));

    /// <summary>
    ///     Checks a text with a rule created with the given limits.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="maxBefore">The value of <c>max-spaces-before</c>, or <see langword="null"/> for the default.</param>
    /// <param name="maxAfter">The value of <c>max-spaces-after</c>, or <see langword="null"/> for the default.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string text, int? maxBefore = null, int? maxAfter = null)
    {
        var options = new List<(string, OptionValue)>();
        if (maxBefore is not null)
        {
            options.Add(("max-spaces-before", OptionValue.Integer(maxBefore.Value)));
        }

        if (maxAfter is not null)
        {
            options.Add(("max-spaces-after", OptionValue.Integer(maxAfter.Value)));
        }

        var rule = Create([.. options]).Rule!;
        return [.. rule.Check(SourceDocument.Create(text))];
    }

    /// <summary>
    ///     Validates that, by default, spaces before a colon are reported at the last space.
    /// </summary>
    [Theory]
    [InlineData("a : 1\n", 1, 2)]
    [InlineData("a  : 1\n", 1, 3)]
    [InlineData("  key   : v\n", 1, 8)]
    [InlineData("a: 1\nb   : 2\n", 2, 4)]
    [InlineData("a  :\n  b\n", 1, 3)]
    [InlineData("- a  : 1\n", 1, 5)]
    public void ColonsRule_Check_SpacesBeforeColon_ReportsAtLastSpace(string text, int line, int column)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding with the message, at the last space
        Assert.Equal([new RuleFinding(line, column, Before)], findings);
    }

    /// <summary>
    ///     Validates that, by default, more than one space after a colon is reported at the last space.
    /// </summary>
    [Theory]
    [InlineData("a:  1\n", 1, 4)]
    [InlineData("a:   1\n", 1, 5)]
    [InlineData("a:\n  b:    c\n", 2, 8)]
    [InlineData("a:    |\n  x\n", 1, 6)]
    [InlineData("a: >\n  x\nb:   2\n", 3, 5)]
    public void ColonsRule_Check_SpacesAfterColon_ReportsAtLastSpace(string text, int line, int column)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding with the message, at the last space
        Assert.Equal([new RuleFinding(line, column, After)], findings);
    }

    /// <summary>
    ///     Validates that spaces before and after the same colon are both reported, in column order.
    /// </summary>
    [Fact]
    public void ColonsRule_Check_SpacesOnBothSides_ReportsBothInOrder()
    {
        // Arrange: a colon with two spaces before it and two after it
        var text = Yaml.Lines("k  :  v # c");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: before at column 3, after at column 6
        Assert.Equal([new RuleFinding(1, 3, Before), new RuleFinding(1, 6, After)], findings);
    }

    /// <summary>
    ///     Validates that spaces after the question mark of an explicit key use the same limit as the colon.
    /// </summary>
    [Theory]
    [InlineData("?  a\n", 1, 3)]
    [InlineData("?   a\n: b\n", 1, 4)]
    public void ColonsRule_Check_SpacesAfterQuestionMark_ReportsAtLastSpace(string text, int line, int column)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding with the question mark message, at the last space
        Assert.Equal([new RuleFinding(line, column, QuestionMark)], findings);
    }

    /// <summary>
    ///     Validates that the colon of an explicit key and its question mark are both checked.
    /// </summary>
    [Fact]
    public void ColonsRule_Check_ExplicitKeyAndValue_ReportsQuestionMarkAndColon()
    {
        // Arrange: an explicit key whose question mark and colon have too many spaces after them
        var text = Yaml.Lines("?   a", ":   b");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: both are reported with their own message
        Assert.Equal([new RuleFinding(1, 4, QuestionMark), new RuleFinding(2, 4, After)], findings);
    }

    /// <summary>
    ///     Validates that nothing is reported when the neighbor of the colon is on another line.
    /// </summary>
    [Theory]
    [InlineData("a:\n  b: 1\n")]
    [InlineData("a:   # comment\n  b: 1\n")]
    [InlineData("a:   \n  b: 1\n")]
    [InlineData("? a\n:\n  b\n")]
    [InlineData("?\n  a\n: b\n")]
    [InlineData("? a  \n: b\n")]
    [InlineData("{a:\n   1}\n")]
    public void ColonsRule_Check_NeighborOnAnotherLine_ReportsNothing(string text)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the spaces before a colon are still reported when the value is on the next line.
    /// </summary>
    [Fact]
    public void ColonsRule_Check_ValueOnNextLine_StillReportsSpacesBeforeColon()
    {
        // Arrange: a key with spaces before its colon and the value on the next line
        var text = Yaml.Lines("a  :", "  b");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: only the spaces before the colon are reported
        Assert.Equal([new RuleFinding(1, 3, Before)], findings);
    }

    /// <summary>
    ///     Validates that the keys of every kind are checked like plain ones.
    /// </summary>
    [Theory]
    [InlineData("*y  : 1\n", 1, 4, Before)]
    [InlineData("&x a  : 1\n", 1, 6, Before)]
    [InlineData("!!str a   : 1\n", 1, 10, Before)]
    [InlineData("'x'  : 1\n", 1, 5, Before)]
    [InlineData("\"x\":   1\n", 1, 7, After)]
    [InlineData("? [a]\n:    b\n", 2, 5, After)]
    public void ColonsRule_Check_KeyKinds_AreCheckedLikePlainKeys(string text, int line, int column, string message)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding of the expected kind at the last space
        Assert.Equal([new RuleFinding(line, column, message)], findings);
    }

    /// <summary>
    ///     Validates that the values of every kind are checked like plain ones.
    /// </summary>
    [Theory]
    [InlineData("a:   &x 1\n", 1, 5, After)]
    [InlineData("a:    !!str c\n", 1, 6, After)]
    [InlineData("a:   *x\n", 1, 5, After)]
    [InlineData("a:    |\n  x\n", 1, 6, After)]
    [InlineData("a:    >\n  x\n", 1, 6, After)]
    public void ColonsRule_Check_ValueKinds_AreCheckedLikePlainValues(string text, int line, int column, string message)
    {
        // Arrange: the text under test

        // Act: check with the defaults, and with the default limits given explicitly
        var findings = Check(text);
        var explicitly = Check(text, maxBefore: 0, maxAfter: 1);

        // Assert: one finding of the expected kind at the last space, whichever way the limits are given
        Assert.Equal([new RuleFinding(line, column, message)], findings);
        Assert.Equal(findings, explicitly);
    }

    /// <summary>
    ///     Validates that the colons of flow mappings, and of mapping entries in flow sequences, are checked like
    ///     those of block mappings.
    /// </summary>
    [Theory]
    [InlineData("{a  : 1}\n", 1, 4, Before)]
    [InlineData("{a:   }\n", 1, 6, After)]
    [InlineData("[a  : b]\n", 1, 4, Before)]
    [InlineData("[a:   b]\n", 1, 6, After)]
    [InlineData("{? a  : b}\n", 1, 6, Before)]
    [InlineData("a: [1,  b  : c]\n", 1, 11, Before)]
    public void ColonsRule_Check_FlowContext_IsCheckedLikeBlockContext(string text, int line, int column, string message)
    {
        // Arrange: the text under test, with carriage return and line feed line endings as well
        var crlf = text.Replace("\n", "\r\n", StringComparison.Ordinal);

        // Act: check with the defaults
        var findings = Check(text);
        var crlfFindings = Check(crlf);

        // Assert: one finding of the expected kind at the last space, with either line ending
        Assert.Equal([new RuleFinding(line, column, message)], findings);
        Assert.Equal(findings, crlfFindings);
    }

    /// <summary>
    ///     Validates that the colon of an alias key that follows it after exactly one space is checked on neither
    ///     side, as in yamllint, even when many spaces follow the colon.
    /// </summary>
    [Theory]
    [InlineData("base: &a foo\n*a : value\n")]
    [InlineData("base: &a foo\n*a :  value\n")]
    [InlineData("base: &a foo\n*a :      value\n")]
    [InlineData("{*a :   value}\n")]
    public void ColonsRule_Check_AliasKeyWithOneSpaceBeforeColon_ReportsNothing(string text)
    {
        // Arrange: the text under test, whose findings are those of yamllint 1.38 (none)

        // Act: check with the defaults, and with the strictest limits, which report the anchor line
        var byDefault = Check(text);
        var strict = Check(text, maxBefore: 0, maxAfter: 0);

        // Assert: neither the gap before nor the gap after the colon of the alias key (the last line) is reported
        var aliasLine = text.Count(c => c == '\n');
        Assert.Empty(byDefault);
        Assert.DoesNotContain(strict, finding => finding.Line == aliasLine);
    }

    /// <summary>
    ///     Validates that an alias key with other than one space before its colon is checked as usual.
    /// </summary>
    [Theory]
    [InlineData("base: &a foo\n*a  :  value\n", 2, 4, Before, 2, 7, After)]
    [InlineData("base: &a foo\n*a   : value\n", 2, 5, Before, 0, 0, null)]
    public void ColonsRule_Check_AliasKeyWithOtherSpacing_IsStillChecked(
        string text,
        int beforeLine,
        int beforeColumn,
        string beforeMessage,
        int afterLine,
        int afterColumn,
        string? afterMessage)
    {
        // Arrange: the text under test, whose findings are those of yamllint 1.38

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the gaps are reported as for any other key
        var expected = new List<RuleFinding> { new(beforeLine, beforeColumn, beforeMessage) };
        if (afterMessage is not null)
        {
            expected.Add(new RuleFinding(afterLine, afterColumn, afterMessage));
        }

        Assert.Equal(expected, findings);
    }

    /// <summary>
    ///     Validates that a colon with no spaces, or one space after it, and text without colons are not reported.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("\n")]
    [InlineData("# only a comment\n")]
    [InlineData("a: 1\n")]
    [InlineData("a:\n  b: [1, 2]\n")]
    [InlineData("{a: 1}\n")]
    [InlineData("? a\n: b\n")]
    [InlineData("- a\n- b\n")]
    [InlineData("a: b  # c\n")]
    [InlineData("--- a\n...\n")]
    public void ColonsRule_Check_Compliant_ReportsNothing(string text)
    {
        // Arrange: the text under test

        // Act: check with the defaults, and with the default limits given explicitly
        var byDefault = Check(text);
        var explicitly = Check(text, maxBefore: 0, maxAfter: 1);

        // Assert: nothing is reported either way
        Assert.Empty(byDefault);
        Assert.Empty(explicitly);
    }

    /// <summary>
    ///     Validates the limit before a colon: the option sets it, and a gap equal to it is accepted.
    /// </summary>
    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(0, 0, 0)]
    [InlineData(1, 1, 0)]
    [InlineData(1, 2, 1)]
    [InlineData(2, 2, 0)]
    [InlineData(2, 3, 1)]
    [InlineData(3, 3, 0)]
    [InlineData(3, 4, 1)]
    public void ColonsRule_Check_MaxSpacesBefore_SetsTheLimit(int limit, int spaces, int expected)
    {
        // Arrange: a key with the given number of spaces before its colon
        var text = "a" + Yaml.Spaces(spaces) + ": 1\n";

        // Act: check with the limit
        var findings = Check(text, maxBefore: limit);

        // Assert: reported only when the spaces exceed the limit, at the last space
        Assert.Equal(expected, findings.Count);
        Assert.All(findings, f => Assert.Equal(new RuleFinding(1, 1 + spaces, Before), f));
    }

    /// <summary>
    ///     Validates the limit after a colon: the option sets it, and a gap equal to it is accepted.
    /// </summary>
    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(0, 0, 0)]
    [InlineData(1, 1, 0)]
    [InlineData(1, 2, 1)]
    [InlineData(2, 2, 0)]
    [InlineData(2, 3, 1)]
    [InlineData(3, 3, 0)]
    [InlineData(3, 4, 1)]
    public void ColonsRule_Check_MaxSpacesAfter_SetsTheLimit(int limit, int spaces, int expected)
    {
        // Arrange: a value with the given number of spaces after its colon
        var text = "a:" + Yaml.Spaces(spaces) + "1\n";

        // Act: check with the limit
        var findings = Check(text, maxAfter: limit);

        // Assert: reported only when the spaces exceed the limit, at the last space
        Assert.Equal(expected, findings.Count);
        Assert.All(findings, f => Assert.Equal(new RuleFinding(1, 2 + spaces, After), f));
    }

    /// <summary>
    ///     Validates that the limit after the colon also applies after the question mark.
    /// </summary>
    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(2, 2, 0)]
    [InlineData(2, 3, 1)]
    [InlineData(-1, 9, 0)]
    public void ColonsRule_Check_MaxSpacesAfter_AppliesToQuestionMark(int limit, int spaces, int expected)
    {
        // Arrange: an explicit key with the given number of spaces after its question mark
        var text = "?" + Yaml.Spaces(spaces) + "a\n";

        // Act: check with the limit
        var findings = Check(text, maxAfter: limit);

        // Assert: reported only when the spaces exceed the limit
        Assert.Equal(expected, findings.Count);
        Assert.All(findings, f => Assert.Equal(new RuleFinding(1, 1 + spaces, QuestionMark), f));
    }

    /// <summary>
    ///     Validates that -1 switches off the check before the colon and leaves the check after it on.
    /// </summary>
    [Fact]
    public void ColonsRule_Check_MaxSpacesBeforeMinusOne_SwitchesOffOnlyThatCheck()
    {
        // Arrange: spaces before and after the colon
        var text = Yaml.Lines("a     :   1");

        // Act: check with the check before the colon off
        var findings = Check(text, maxBefore: -1);

        // Assert: only the spaces after the colon are reported
        Assert.Equal([new RuleFinding(1, 10, After)], findings);
    }

    /// <summary>
    ///     Validates that -1 switches off the check after the colon and the question mark and leaves the check
    ///     before the colon on.
    /// </summary>
    [Fact]
    public void ColonsRule_Check_MaxSpacesAfterMinusOne_SwitchesOffOnlyThatCheck()
    {
        // Arrange: spaces before and after the colon, and after a question mark
        var text = Yaml.Lines("a     :   1", "?    b", ":    c");

        // Act: check with the check after the colon off
        var findings = Check(text, maxAfter: -1);

        // Assert: only the spaces before the colon are reported
        Assert.Equal([new RuleFinding(1, 6, Before)], findings);
    }

    /// <summary>
    ///     Validates that -1 for both options reports nothing.
    /// </summary>
    [Fact]
    public void ColonsRule_Check_BothMinusOne_ReportsNothing()
    {
        // Arrange: spaces everywhere
        var text = Yaml.Lines("a     :   1", "?    b", ":    c");

        // Act: check with both checks off
        var findings = Check(text, maxBefore: -1, maxAfter: -1);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that carriage return line feed endings give the same findings as line feed endings.
    /// </summary>
    [Fact]
    public void ColonsRule_Check_CrlfAndLf_GiveSameFindings()
    {
        // Arrange: the same lines with both line endings
        string[] lines = ["a  : 1", "b:   2", "?  c", ":    d"];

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
    public void ColonsRule_Check_NoFinalLineBreak_ReportsLikeWithOne()
    {
        // Arrange: a key with spaces before its colon, and a value with spaces after it, without a final line feed
        var text = Yaml.LinesWithoutFinalNewline("a  : 1", "b:   2");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: both are reported
        Assert.Equal([new RuleFinding(1, 3, Before), new RuleFinding(2, 5, After)], findings);
    }

    /// <summary>
    ///     Validates that the columns count code points, so that characters outside the Basic Multilingual Plane
    ///     do not shift a finding.
    /// </summary>
    [Fact]
    public void ColonsRule_Check_AstralCharacterBeforeColon_ReportsCodePointColumn()
    {
        // Arrange: a key that is one astral character, followed by two spaces and a colon
        var text = Yaml.Lines("\U0001F600  : 1", "\U0001F600:   2");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the columns count the astral character once, not as two UTF-16 units
        Assert.Equal([new RuleFinding(1, 3, Before), new RuleFinding(2, 5, After)], findings);
    }

    /// <summary>
    ///     Validates that every document of a stream is checked.
    /// </summary>
    [Fact]
    public void ColonsRule_Check_SeveralDocuments_ChecksEachOne()
    {
        // Arrange: two documents with a violation each
        var text = Yaml.Lines("---", "a:  1", "...", "---", "b  : 2");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: both are reported, in order
        Assert.Equal([new RuleFinding(2, 4, After), new RuleFinding(5, 3, Before)], findings);
    }

    /// <summary>
    ///     Validates that a syntax error does not stop the rule from checking the text before the error.
    /// </summary>
    [Fact]
    public void ColonsRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError()
    {
        // Arrange: a first line with spaces before the colon, and a quoted scalar that is never closed
        var text = Yaml.Lines("a  : 1", "b: 'x");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the finding before the error is reported
        Assert.Equal([new RuleFinding(1, 3, Before)], findings);
    }

    /// <summary>
    ///     Validates that a failure before any token was settled leaves nothing to check and does not throw.
    /// </summary>
    [Theory]
    [InlineData("'x\n")]
    [InlineData("a  : 'x\n")]
    public void ColonsRule_Check_FailureBeforeContent_ReportsNothing(string text)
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
    public void ColonsRule_Create_NoOptions_CreatesRuleWithId()
    {
        // Arrange: no options

        // Act: create the rule
        var creation = Create();

        // Assert: a rule with the identifier and no problems
        Assert.Empty(creation.Problems);
        Assert.Equal("colons", Assert.IsType<ColonsRule>(creation.Rule).Id);
        Assert.Equal("colons", ColonsRule.Descriptor.Id);
    }

    /// <summary>
    ///     Validates that the defaults are 0 before and 1 after the colon.
    /// </summary>
    [Fact]
    public void ColonsRule_Check_NoOptions_UsesDefaultLimits()
    {
        // Arrange: no space before and one space after is the limit, so one more of each is reported
        var within = Yaml.Lines("a: 1");
        var over = Yaml.Lines("a : 1", "b:  2");

        // Act: check both with the defaults
        var withinFindings = Check(within);
        var overFindings = Check(over);

        // Assert: the text within the limits is clean, and each text over a limit is reported
        Assert.Empty(withinFindings);
        Assert.Equal([new RuleFinding(1, 2, Before), new RuleFinding(2, 4, After)], overFindings);
    }

    /// <summary>
    ///     Validates that a value of the wrong kind is reported with the option name and that no rule is created.
    /// </summary>
    [Theory]
    [InlineData("max-spaces-before", "boolean")]
    [InlineData("max-spaces-before", "text")]
    [InlineData("max-spaces-before", "quoted")]
    [InlineData("max-spaces-before", "list")]
    [InlineData("max-spaces-after", "boolean")]
    [InlineData("max-spaces-after", "text")]
    [InlineData("max-spaces-after", "quoted")]
    [InlineData("max-spaces-after", "list")]
    public void ColonsRule_Create_LimitOfWrongKind_ReportsOptionProblem(string option, string kind)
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
    [InlineData("max-spaces-before", int.MinValue, false)]
    [InlineData("max-spaces-before", -1, true)]
    [InlineData("max-spaces-before", int.MaxValue, true)]
    [InlineData("max-spaces-after", -2, false)]
    [InlineData("max-spaces-after", int.MinValue, false)]
    [InlineData("max-spaces-after", -1, true)]
    [InlineData("max-spaces-after", int.MaxValue, true)]
    public void ColonsRule_Create_LimitRange_RejectsBelowMinusOne(string option, int value, bool accepted)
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
    public void ColonsRule_Create_UnknownAndInvalidOptions_AreReportedTogether()
    {
        // Arrange: an unknown option and an invalid value
        var creation = Create(("min-spaces-after", OptionValue.Integer(1)), ("max-spaces-before", OptionValue.Integer(-5)));

        // Act and assert: no rule, and both options are named
        Assert.Null(creation.Rule);
        Assert.Equal(["max-spaces-before", "min-spaces-after"], creation.Problems.Select(p => p.OptionName).Order(StringComparer.Ordinal));
        Assert.Contains(
            "the allowed options are: max-spaces-before, max-spaces-after",
            creation.Problems.First(p => p.OptionName == "min-spaces-after").Message);
    }

    /// <summary>
    ///     Validates that a null document is rejected when the rule is called, not when the findings are read.
    /// </summary>
    [Fact]
    public void ColonsRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: a rule with the defaults
        var rule = Create().Rule!;

        // Act and assert: the call throws without enumerating the result
        var exception = Assert.Throws<ArgumentNullException>(() => rule.Check(null!));
        Assert.Equal("document", exception.ParamName);
    }
}
