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
///     Unit tests for <see cref="EmptyLinesRule"/>.
/// </summary>
/// <remarks>
///     The documents are built from lines so that blank lines and their terminators are explicit. The expected
///     counts follow the algorithm of yamllint.
/// </remarks>
public class EmptyLinesRuleTests
{
    /// <summary>
    ///     Creates the rule from the given options.
    /// </summary>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The rule.</returns>
    private static ILintRule CreateRule(params (string Name, int Value)[] options) =>
        EmptyLinesRule.Descriptor.Create(options.ToDictionary(o => o.Name, o => OptionValue.Integer(o.Value))).Rule!;

    /// <summary>
    ///     Checks a text with a rule created from the given options.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string text, params (string Name, int Value)[] options) =>
        [.. CreateRule(options).Check(SourceDocument.Create(text))];

    /// <summary>
    ///     Builds the finding that the rule reports for a run of blank lines.
    /// </summary>
    /// <param name="line">The line number of the last blank line of the run.</param>
    /// <param name="count">The number of blank lines in the run.</param>
    /// <param name="max">The limit that applied.</param>
    /// <returns>The finding.</returns>
    private static RuleFinding Finding(int line, int count, int max) =>
        new(line, 1, $"too many blank lines ({count} > {max})");

    /// <summary>
    ///     Validates that a document without blank lines has no findings.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Check_NoBlankLines_ReportsNothing()
    {
        // Arrange: lines of text only
        var text = Yaml.Lines("a: 1", "b: 2");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates the boundary of <c>max</c> inside a document: a run is reported when it has more blank lines
    ///     than the limit, once, at its last blank line.
    /// </summary>
    [Theory]
    [InlineData(0, 1, true)]
    [InlineData(0, 0, false)]
    [InlineData(1, 1, false)]
    [InlineData(1, 2, true)]
    [InlineData(2, 2, false)]
    [InlineData(2, 3, true)]
    [InlineData(2, 4, true)]
    [InlineData(3, 3, false)]
    [InlineData(3, 4, true)]
    public void EmptyLinesRule_Check_MaxBoundary_ReportsRunAtLastBlankLine(int max, int blanks, bool expectFinding)
    {
        // Arrange: a document with a run of blank lines between two lines of text
        var lines = new[] { "a: 1" }.Concat(Enumerable.Repeat(string.Empty, blanks)).Append("b: 2").ToArray();
        var text = Yaml.Lines(lines);

        // Act: check with the limit
        var findings = Check(text, ("max", max));

        // Assert: one finding at the last blank line of the run (line number 1 + blanks), or none
        if (expectFinding)
        {
            Assert.Equal([Finding(1 + blanks, blanks, max)], findings);
        }
        else
        {
            Assert.Empty(findings);
        }
    }

    /// <summary>
    ///     Validates that the default limit inside the document is two blank lines.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Check_DefaultMax_AllowsTwoAndReportsThree()
    {
        // Arrange: a run of two blank lines, then a run of three
        var text = Yaml.Lines("a", string.Empty, string.Empty, "b", string.Empty, string.Empty, string.Empty, "c");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: only the second run is reported, at its last line
        Assert.Equal([Finding(7, 3, 2)], findings);
    }

    /// <summary>
    ///     Validates that each run that is too long gets its own finding.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Check_SeveralRuns_ReportsEachOnce()
    {
        // Arrange: two runs of two blank lines with a limit of one
        var text = Yaml.Lines("a", string.Empty, string.Empty, "b", string.Empty, string.Empty, "c");

        // Act: check with max 1
        var findings = Check(text, ("max", 1));

        // Assert: both runs are reported at their last lines
        Assert.Equal([Finding(3, 2, 1), Finding(6, 2, 1)], findings);
    }

    /// <summary>
    ///     Validates that blank lines at the start are limited by <c>max-start</c>, which has precedence over
    ///     <c>max</c>.
    /// </summary>
    [Theory]
    [InlineData(0, 1, 5, true)]
    [InlineData(0, 2, 5, true)]
    [InlineData(1, 1, 0, false)]
    [InlineData(1, 2, 5, true)]
    [InlineData(2, 2, 0, false)]
    [InlineData(2, 3, 5, true)]
    public void EmptyLinesRule_Check_StartBlankLines_UseMaxStart(int maxStart, int blanks, int max, bool expectFinding)
    {
        // Arrange: blank lines before the first line of text
        var lines = Enumerable.Repeat(string.Empty, blanks).Append("a: 1").ToArray();
        var text = Yaml.Lines(lines);

        // Act: check with both limits
        var findings = Check(text, ("max", max), ("max-start", maxStart));

        // Assert: the start limit decides, whatever max is; the finding is on the last blank line
        if (expectFinding)
        {
            Assert.Equal([Finding(blanks, blanks, maxStart)], findings);
        }
        else
        {
            Assert.Empty(findings);
        }
    }

    /// <summary>
    ///     Validates that blank lines at the end are limited by <c>max-end</c>, which has precedence over
    ///     <c>max</c>.
    /// </summary>
    [Theory]
    [InlineData(0, 1, 5, true)]
    [InlineData(0, 2, 5, true)]
    [InlineData(1, 1, 0, false)]
    [InlineData(1, 2, 5, true)]
    [InlineData(2, 2, 0, false)]
    [InlineData(2, 3, 5, true)]
    public void EmptyLinesRule_Check_EndBlankLines_UseMaxEnd(int maxEnd, int blanks, int max, bool expectFinding)
    {
        // Arrange: blank lines after the last line of text
        var lines = new[] { "a: 1" }.Concat(Enumerable.Repeat(string.Empty, blanks)).ToArray();
        var text = Yaml.Lines(lines);

        // Act: check with both limits
        var findings = Check(text, ("max", max), ("max-end", maxEnd));

        // Assert: the end limit decides, whatever max is; the finding is on the last line
        if (expectFinding)
        {
            Assert.Equal([Finding(1 + blanks, blanks, maxEnd)], findings);
        }
        else
        {
            Assert.Empty(findings);
        }
    }

    /// <summary>
    ///     Validates that a document of only blank lines uses the end limit, which wins over the start limit.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Check_OnlyBlankLines_EndLimitWinsOverStartLimit()
    {
        // Arrange: three blank lines and nothing else
        var text = Yaml.Lines(string.Empty, string.Empty, string.Empty);

        // Act: check with the defaults, then with a generous end limit
        var byDefault = Check(text);
        var withEnd = Check(text, ("max-end", 3));

        // Assert: the default end limit of zero reports the run; an end limit of three accepts it although the
        // start limit is zero
        Assert.Equal([Finding(3, 3, 0)], byDefault);
        Assert.Empty(withEnd);
    }

    /// <summary>
    ///     Validates the exception for a document that consists of one line terminator.
    /// </summary>
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void EmptyLinesRule_Check_DocumentOfOneTerminator_IsAccepted(string text)
    {
        // Arrange: the text is given by the data

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that blank lines with carriage return and line feed terminators are counted like the others.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Check_CrlfBlankLines_AreCounted()
    {
        // Arrange: three blank lines with carriage return and line feed terminators inside the document
        var text = Yaml.LinesCrlf("a: 1", string.Empty, string.Empty, string.Empty, "b: 2");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: reported at the last blank line
        Assert.Equal([Finding(4, 3, 2)], findings);
    }

    /// <summary>
    ///     Validates that the blank lines of a run with mixed terminators are counted together.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Check_MixedTerminatorsInRun_AreCountedTogether()
    {
        // Arrange: a line, then blank lines ended by a line feed, by carriage return and line feed, and by a line feed
        var text = "a\n" + "\n" + "\r\n" + "\n" + "b\n";

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding for the three blank lines, at the last of them
        Assert.Equal([Finding(4, 3, 2)], findings);
    }

    /// <summary>
    ///     Validates that a line of spaces is not blank for this rule.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Check_WhitespaceOnlyLines_AreNotBlank()
    {
        // Arrange: three lines of spaces between two lines of text
        var text = Yaml.Lines("a", Yaml.Spaces(1), Yaml.Spaces(2), Yaml.Spaces(3), "b");

        // Act: check with a limit of zero
        var findings = Check(text, ("max", 0));

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the empty text and a document without a final line feed are handled.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Check_EmptyTextAndUnterminatedLastLine_ReportNothing()
    {
        // Arrange: the empty text and a document whose last line has no terminator
        var unterminated = Yaml.LinesWithoutFinalNewline("a", string.Empty, "b");

        // Act: check both
        var empty = Check(string.Empty, ("max", 0));
        var findings = Check(unterminated, ("max", 1));

        // Assert: nothing is reported
        Assert.Empty(empty);
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates the defaults when no option is set and that every option is accepted.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Create_NoOptionsAndValidOptions_CreatesRule()
    {
        // Arrange: no options, and all three options
        var none = new Dictionary<string, OptionValue>();
        var all = new Dictionary<string, OptionValue>
        {
            ["max"] = OptionValue.Integer(1),
            ["max-start"] = OptionValue.Integer(2),
            ["max-end"] = OptionValue.Integer(3)
        };

        // Act: create the rule both ways
        var withDefaults = EmptyLinesRule.Descriptor.Create(none);
        var withOptions = EmptyLinesRule.Descriptor.Create(all);

        // Assert: both are created without problems
        Assert.Equal("empty-lines", withDefaults.Rule?.Id);
        Assert.Equal("empty-lines", EmptyLinesRule.Descriptor.Id);
        Assert.Empty(withDefaults.Problems);
        Assert.Equal("empty-lines", withOptions.Rule?.Id);
        Assert.Empty(withOptions.Problems);
    }

    /// <summary>
    ///     Validates that negative numbers, values of the wrong kind, and unknown options are reported together.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Create_InvalidOptions_ReportsEveryProblem()
    {
        // Arrange: a negative limit, a text value, and an unknown option
        var options = new Dictionary<string, OptionValue>
        {
            ["max"] = OptionValue.Integer(-2),
            ["max-start"] = OptionValue.Text("none"),
            ["max-middle"] = OptionValue.Integer(1)
        };

        // Act: create the rule
        var creation = EmptyLinesRule.Descriptor.Create(options);

        // Assert: no rule, and every option is named
        Assert.Null(creation.Rule);
        Assert.Equal(["max-middle", "max", "max-start"], creation.Problems.Select(p => p.OptionName));
    }

    /// <summary>
    ///     Validates that every option has the documented default when it is not set: two blank lines inside
    ///     the document, none at the start, and none at the end.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Check_NoOptions_AppliesEachDocumentedDefault()
    {
        // Arrange: a document with a run of two blank lines inside, one at the start, and one at the end
        var inside = Yaml.Lines("a: 1", string.Empty, string.Empty, "b: 2");
        var start = Yaml.Lines(string.Empty, "a: 1");
        var end = Yaml.Lines("a: 1", string.Empty);
        var tooMany = Yaml.Lines("a: 1", string.Empty, string.Empty, string.Empty, "b: 2");

        // Act: check each with no options
        var insideFindings = Check(inside);
        var startFindings = Check(start);
        var endFindings = Check(end);
        var tooManyFindings = Check(tooMany);

        // Assert: max is 2, max-start is 0, and max-end is 0
        Assert.Empty(insideFindings);
        Assert.Equal([Finding(1, 1, 0)], startFindings);
        Assert.Equal([Finding(2, 1, 0)], endFindings);
        Assert.Equal([Finding(4, 3, 2)], tooManyFindings);
    }

    /// <summary>
    ///     Validates that each option that is invalid is reported on its own, including <c>max-end</c>.
    /// </summary>
    /// <param name="name">The option name.</param>
    /// <param name="useText">Whether to give text rather than a negative number.</param>
    [Theory]
    [InlineData("max", false)]
    [InlineData("max", true)]
    [InlineData("max-start", false)]
    [InlineData("max-start", true)]
    [InlineData("max-end", false)]
    [InlineData("max-end", true)]
    public void EmptyLinesRule_Create_SingleInvalidOption_ReportsThatOption(string name, bool useText)
    {
        // Arrange: one option with a negative number or text
        var options = new Dictionary<string, OptionValue>
        {
            [name] = useText ? OptionValue.Text("none") : OptionValue.Integer(-1)
        };

        // Act: create the rule
        var creation = EmptyLinesRule.Descriptor.Create(options);

        // Assert: no rule, and the one problem names the option and what is accepted
        Assert.Null(creation.Rule);
        var problem = Assert.Single(creation.Problems);
        Assert.Equal(name, problem.OptionName);
        Assert.Contains("whole number at least 0", problem.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a null document is rejected immediately.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: the rule
        var rule = CreateRule();

        // Act and assert: the call itself throws
        Assert.Throws<ArgumentNullException>(() => rule.Check(null!));
    }
}
