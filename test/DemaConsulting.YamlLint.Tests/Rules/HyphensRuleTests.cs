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
///     Unit tests for <see cref="HyphensRule"/>.
/// </summary>
/// <remarks>
///     The expected findings are the output of yamllint 1.38 for the same texts. Documents are built from lines
///     where line endings and a missing final line feed matter. Directive comments are applied by the linting
///     engine, not by the rule; the engine tests cover them.
/// </remarks>
public class HyphensRuleTests
{
    /// <summary>
    ///     The message for too many spaces after a hyphen.
    /// </summary>
    private const string TooMany = "too many spaces after hyphen";

    /// <summary>
    ///     Creates the rule from the given options.
    /// </summary>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The creation result.</returns>
    private static RuleCreation Create(params (string Name, OptionValue Value)[] options) =>
        HyphensRule.Descriptor.Create(options.ToDictionary(o => o.Name, o => o.Value));

    /// <summary>
    ///     Checks a text with a rule created with the given limit.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="maxAfter">The value of <c>max-spaces-after</c>, or <see langword="null"/> for the default.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string text, int? maxAfter = null)
    {
        var rule = (maxAfter is null ? Create() : Create(("max-spaces-after", OptionValue.Integer(maxAfter.Value)))).Rule!;
        return [.. rule.Check(SourceDocument.Create(text))];
    }

    /// <summary>
    ///     Validates that, by default, more than one space after a hyphen is reported at the last space.
    /// </summary>
    [Theory]
    [InlineData("-  a\n", 1, 3)]
    [InlineData("-   a\n", 1, 4)]
    [InlineData("k:\n-   a\n", 2, 4)]
    [InlineData("-   |\n  x\n", 1, 4)]
    [InlineData("-   &x a\n", 1, 4)]
    [InlineData("-  !!str a\n", 1, 3)]
    [InlineData("-   a", 1, 4)]
    public void HyphensRule_Check_SpacesAfterHyphen_ReportsAtLastSpace(string text, int line, int column)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding with the message, at the last space
        Assert.Equal([new RuleFinding(line, column, TooMany)], findings);
    }

    /// <summary>
    ///     Validates that every entry of a list is checked.
    /// </summary>
    [Fact]
    public void HyphensRule_Check_SeveralEntries_ReportsEachEntryOverTheLimit()
    {
        // Arrange: a list with one compliant and two non-compliant entries
        var text = Yaml.Lines("- a", "-   b", "-     c");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the two entries over the limit are reported
        Assert.Equal([new RuleFinding(2, 4, TooMany), new RuleFinding(3, 6, TooMany)], findings);
    }

    /// <summary>
    ///     Validates that the spaces are counted up to a nested hyphen or a key.
    /// </summary>
    [Theory]
    [InlineData("-   - a\n", 1, 4)]
    [InlineData("- -   a\n", 1, 6)]
    [InlineData("-   k: v\n", 1, 4)]
    public void HyphensRule_Check_NestedContent_CountsSpacesUpToTheContent(string text, int line, int column)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding at the last space before the content
        var finding = Assert.Single(findings);
        Assert.Equal((line, column, TooMany), (finding.Line, finding.Column, finding.Message));
    }

    /// <summary>
    ///     Validates that nothing is reported when the content of the entry is on another line.
    /// </summary>
    [Theory]
    [InlineData("-\n  a\n")]
    [InlineData("-    # comment\n  a\n")]
    [InlineData("-   \n  a\n")]
    [InlineData("-")]
    [InlineData("-\n")]
    public void HyphensRule_Check_ContentOnAnotherLine_ReportsNothing(string text)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that hyphens that are not list entries are not checked.
    /// </summary>
    [Theory]
    [InlineData("a: \"-   b\"\n")]
    [InlineData("a: x -   y\n")]
    [InlineData("a: -b\n")]
    [InlineData("-a\n")]
    [InlineData("--- a\n")]
    [InlineData("[a, -b]\n")]
    public void HyphensRule_Check_HyphenThatIsNotAnEntry_ReportsNothing(string text)
    {
        // Arrange: the text under test, which has no list entry
        var kinds = SourceDocument.Create(text).Tokens.Tokens.Select(t => t.Kind);

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the scanner sees no list entry, and nothing is reported
        Assert.DoesNotContain(TokenKind.BlockEntry, kinds);
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that text that complies is not reported.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("# only a comment\n")]
    [InlineData("a: 1\n")]
    [InlineData("- a\n- b\n")]
    [InlineData("k:\n  - a\n  - b: c\n")]
    [InlineData("- - a\n")]
    public void HyphensRule_Check_Compliant_ReportsNothing(string text)
    {
        // Arrange: the text under test

        // Act: check with the defaults, and with the default limit given explicitly
        var byDefault = Check(text);
        var explicitly = Check(text, maxAfter: 1);

        // Assert: nothing is reported either way
        Assert.Empty(byDefault);
        Assert.Empty(explicitly);
    }

    /// <summary>
    ///     Validates the limit: the option sets it, and a gap equal to it is accepted.
    /// </summary>
    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(1, 1, 0)]
    [InlineData(1, 2, 1)]
    [InlineData(2, 2, 0)]
    [InlineData(2, 3, 1)]
    [InlineData(3, 3, 0)]
    [InlineData(3, 4, 1)]
    public void HyphensRule_Check_MaxSpacesAfter_SetsTheLimit(int limit, int spaces, int expected)
    {
        // Arrange: an entry with the given number of spaces after its hyphen
        var text = "-" + Yaml.Spaces(spaces) + "a\n";

        // Act: check with the limit
        var findings = Check(text, limit);

        // Assert: reported only when the spaces exceed the limit, at the last space
        Assert.Equal(expected, findings.Count);
        Assert.All(findings, f => Assert.Equal(new RuleFinding(1, 1 + spaces, TooMany), f));
    }

    /// <summary>
    ///     Validates that -1 switches the check off.
    /// </summary>
    [Fact]
    public void HyphensRule_Check_MinusOne_SwitchesOffTheCheck()
    {
        // Arrange: an entry with many spaces after its hyphen
        var text = Yaml.Lines("-         a");

        // Act: check with the check off
        var findings = Check(text, -1);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that carriage return line feed endings give the same findings as line feed endings.
    /// </summary>
    [Fact]
    public void HyphensRule_Check_CrlfAndLf_GiveSameFindings()
    {
        // Arrange: the same lines with both line endings
        string[] lines = ["-   a", "-  b", "- c"];

        // Act: check both
        var lf = Check(Yaml.Lines(lines));
        var crlf = Check(Yaml.LinesCrlf(lines));

        // Assert: the same two findings
        Assert.Equal(lf, crlf);
        Assert.Equal(2, lf.Count);
    }

    /// <summary>
    ///     Validates that a text without a final line break is checked like one with it.
    /// </summary>
    [Fact]
    public void HyphensRule_Check_NoFinalLineBreak_ReportsLikeWithOne()
    {
        // Arrange: a list without a final line feed
        var text = Yaml.LinesWithoutFinalNewline("- a", "-   b");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the entry over the limit is reported
        Assert.Equal([new RuleFinding(2, 4, TooMany)], findings);
    }

    /// <summary>
    ///     Validates that the columns count code points, so that characters outside the Basic Multilingual Plane
    ///     do not shift a finding.
    /// </summary>
    [Fact]
    public void HyphensRule_Check_AstralCharacterInEarlierEntry_ReportsCodePointColumn()
    {
        // Arrange: an entry with an astral character, then an entry with spaces after its hyphen
        var text = Yaml.Lines("- \U0001F600", "-   \U0001F600");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the line and column are those of the code points
        Assert.Equal([new RuleFinding(2, 4, TooMany)], findings);
    }

    /// <summary>
    ///     Validates that every document of a stream is checked.
    /// </summary>
    [Fact]
    public void HyphensRule_Check_SeveralDocuments_ChecksEachOne()
    {
        // Arrange: two documents with a violation each
        var text = Yaml.Lines("---", "-   a", "...", "---", "-    b");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: both are reported, in order
        Assert.Equal([new RuleFinding(2, 4, TooMany), new RuleFinding(5, 5, TooMany)], findings);
    }

    /// <summary>
    ///     Validates that a syntax error does not stop the rule from checking the text before the error.
    /// </summary>
    [Fact]
    public void HyphensRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError()
    {
        // Arrange: a first entry with spaces after its hyphen, and a quoted scalar that is never closed
        var text = Yaml.Lines("-   a", "- 'x");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the finding before the error is reported
        Assert.Equal([new RuleFinding(1, 4, TooMany)], findings);
    }

    /// <summary>
    ///     Validates that a failure before any token was settled leaves nothing to check and does not throw.
    /// </summary>
    [Theory]
    [InlineData("'x\n")]
    [InlineData("-   'x\n")]
    public void HyphensRule_Check_FailureBeforeContent_ReportsNothing(string text)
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
    public void HyphensRule_Create_NoOptions_CreatesRuleWithId()
    {
        // Arrange: no options

        // Act: create the rule
        var creation = Create();

        // Assert: a rule with the identifier and no problems
        Assert.Empty(creation.Problems);
        Assert.Equal("hyphens", Assert.IsType<HyphensRule>(creation.Rule).Id);
        Assert.Equal("hyphens", HyphensRule.Descriptor.Id);
    }

    /// <summary>
    ///     Validates that the default limit is one space.
    /// </summary>
    [Fact]
    public void HyphensRule_Check_NoOptions_UsesDefaultLimit()
    {
        // Arrange: one space is within the limit, two are not
        var within = Yaml.Lines("- a");
        var over = Yaml.Lines("-  a");

        // Act: check both with the defaults
        var withinFindings = Check(within);
        var overFindings = Check(over);

        // Assert: only the second is reported
        Assert.Empty(withinFindings);
        Assert.Equal([new RuleFinding(1, 3, TooMany)], overFindings);
    }

    /// <summary>
    ///     Validates that a value of the wrong kind is reported with the option name and that no rule is created.
    /// </summary>
    [Theory]
    [InlineData("boolean")]
    [InlineData("text")]
    [InlineData("quoted")]
    [InlineData("list")]
    public void HyphensRule_Create_LimitOfWrongKind_ReportsOptionProblem(string kind)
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
        var creation = Create(("max-spaces-after", value));

        // Assert: no rule, and one problem that names the option and what is accepted
        Assert.Null(creation.Rule);
        var problem = Assert.Single(creation.Problems);
        Assert.Equal("max-spaces-after", problem.OptionName);
        Assert.Equal("option \"max-spaces-after\" must be a whole number at least -1", problem.Message);
    }

    /// <summary>
    ///     Validates that a limit below -1 is rejected and that -1 and larger limits are accepted.
    /// </summary>
    [Theory]
    [InlineData(-2, false)]
    [InlineData(int.MinValue, false)]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(int.MaxValue, true)]
    public void HyphensRule_Create_LimitRange_RejectsBelowMinusOne(int value, bool accepted)
    {
        // Arrange: a whole number at, below, or above the lower bound

        // Act: create the rule
        var creation = Create(("max-spaces-after", OptionValue.Integer(value)));

        // Assert: accepted from -1, otherwise a problem that names the option
        if (accepted)
        {
            Assert.Empty(creation.Problems);
            Assert.NotNull(creation.Rule);
        }
        else
        {
            Assert.Null(creation.Rule);
            Assert.Equal("max-spaces-after", Assert.Single(creation.Problems).OptionName);
        }
    }

    /// <summary>
    ///     Validates that an unknown option is reported together with an invalid one.
    /// </summary>
    [Fact]
    public void HyphensRule_Create_UnknownAndInvalidOptions_AreReportedTogether()
    {
        // Arrange: an unknown option and an invalid value
        var creation = Create(("max-spaces-before", OptionValue.Integer(1)), ("max-spaces-after", OptionValue.Integer(-5)));

        // Act and assert: no rule, and both options are named
        Assert.Null(creation.Rule);
        Assert.Equal(["max-spaces-after", "max-spaces-before"], creation.Problems.Select(p => p.OptionName).Order(StringComparer.Ordinal));
        Assert.Contains(
            "the allowed options are: max-spaces-after",
            creation.Problems.First(p => p.OptionName == "max-spaces-before").Message);
    }

    /// <summary>
    ///     Validates that a null document is rejected when the rule is called, not when the findings are read.
    /// </summary>
    [Fact]
    public void HyphensRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: a rule with the defaults
        var rule = Create().Rule!;

        // Act and assert: the call throws without enumerating the result
        var exception = Assert.Throws<ArgumentNullException>(() => rule.Check(null!));
        Assert.Equal("document", exception.ParamName);
    }
}
