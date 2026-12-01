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
}
