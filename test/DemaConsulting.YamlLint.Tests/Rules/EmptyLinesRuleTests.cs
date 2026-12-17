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
    ///     Validates that the blank lines of a run whose terminators alternate between a line feed and a carriage
    ///     return pair are all counted.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Check_AlternatingTerminatorsInRun_AreAllCounted()
    {
        // Arrange: four blank lines ended alternately by a line feed and a carriage return pair
        const string text = "a: 1\r\n" + "\n" + "\r\n" + "\n" + "\r\n" + "b: 2\r\n";

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding for the four blank lines, at the last of them
        Assert.Equal([Finding(5, 4, 2)], findings);
    }

    /// <summary>
    ///     Validates that a run whose terminators alternate is cut from the end down to the allowed number.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Analyze_AlternatingTerminatorsInRun_AreCutFromTheEnd()
    {
        // Arrange: four blank lines ended alternately by a line feed and a carriage return pair
        const string text = "a: 1\r\n" + "\n" + "\r\n" + "\n" + "\r\n" + "b: 2\r\n";

        // Act: analyze with the defaults
        var fixes = Analyze(text);

        // Assert: the two surplus terminators go and the allowed two blank lines stay
        Assert.Equal("a: 1\r\n\n\r\nb: 2\r\n", RuleFixing.Apply(text, fixes));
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

    /// <summary>
    ///     Analyzes a text with the rule created from the given options.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The fixes.</returns>
    private static List<RuleFix> Analyze(string text, params (string Name, int Value)[] options) =>
        RuleFixing.Analyze(EmptyLinesRule.Descriptor, text, [.. options.Select(o => RuleFixing.Int(o.Name, o.Value))]);

    /// <summary>
    ///     Validates the exact edit that deletes the surplus terminators of a run: the last ones of the run, so that
    ///     the terminator of the line in front of the run stays.
    /// </summary>
    [Theory]
    [InlineData("a: 1\n\n\n\nb: 2\n", 4, 3, 7, 8)]
    [InlineData("a: 1\n\n\n\n\n\nb: 2\n", 6, 5, 7, 10)]
    [InlineData("a: 1\r\n\r\n\r\n\r\nb: 2\r\n", 4, 3, 10, 12)]
    [InlineData("a: 1\r\n\r\n\r\n\r\n\r\n\r\nb: 2\r\n", 6, 5, 10, 16)]
    public void EmptyLinesRule_Analyze_RunTooLong_DeletesTheSurplusTerminatorsAtTheEnd(string text, int line, int count, int start, int end)
    {
        // Arrange: a run of blank lines in the middle of a document, longer than the default maximum of two

        // Act: analyze with the defaults
        var fix = Assert.Single(Analyze(text));

        // Assert: one finding at the last blank line, whose fix deletes as many terminators as there are too many
        Assert.Equal(Finding(line, count, 2), fix.Finding);
        Assert.Equal([TextEdit.Delete(start, end)], fix.Edits);
    }

    /// <summary>
    ///     Validates the boundary of <c>max</c>: a run at the limit has no fix, a run one above it has a fix that
    ///     leaves exactly the limit.
    /// </summary>
    [Theory]
    [InlineData(0, 0, "a: 1\nb: 2\n", false)]
    [InlineData(0, 1, "a: 1\n\nb: 2\n", true)]
    [InlineData(1, 1, "a: 1\n\nb: 2\n", false)]
    [InlineData(1, 2, "a: 1\n\n\nb: 2\n", true)]
    [InlineData(2, 2, "a: 1\n\n\nb: 2\n", false)]
    [InlineData(2, 3, "a: 1\n\n\n\nb: 2\n", true)]
    [InlineData(5, 5, "a: 1\n\n\n\n\n\nb: 2\n", false)]
    [InlineData(5, 6, "a: 1\n\n\n\n\n\n\nb: 2\n", true)]
    public void EmptyLinesRule_Analyze_MaxBoundary_LeavesExactlyTheLimit(int max, int blanks, string text, bool expectFix)
    {
        // Arrange: a run of the given number of blank lines in the middle of a document
        Assert.Equal(blanks, text.Count(c => c == '\n') - 2);

        // Act: analyze with the given maximum
        var fixes = Analyze(text, ("max", max));

        // Assert: nothing at the limit; above it the run is cut to the limit
        Assert.Equal(expectFix, fixes.Count == 1);
        Assert.Equal("a: 1\n" + new string('\n', Math.Min(blanks, max)) + "b: 2\n", RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that the run at the start of the document is cut to <c>max-start</c>, with the first blank line
    ///     counted, and that a run of exactly <c>max-start</c> lines is accepted.
    /// </summary>
    [Theory]
    [InlineData("\na: 1\n", 0, "a: 1\n")]
    [InlineData("\n\n\na: 1\n", 0, "a: 1\n")]
    [InlineData("\n\n\na: 1\n", 1, "\na: 1\n")]
    [InlineData("\n\n\na: 1\n", 2, "\n\na: 1\n")]
    [InlineData("\n\n\na: 1\n", 3, "\n\n\na: 1\n")]
    [InlineData("\r\n\r\n\r\na: 1\r\n", 1, "\r\na: 1\r\n")]
    public void EmptyLinesRule_Analyze_StartRun_IsCutToMaxStart(string text, int maxStart, string expected)
    {
        // Arrange: blank lines in front of the first line

        // Act: analyze with the given limit for the start (the maximum of two is not what limits here)
        var fixes = Analyze(text, ("max-start", maxStart), ("max", 5));

        // Assert: the start run is cut to the limit
        Assert.Equal(expected, RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that the run at the end of the document is cut to <c>max-end</c>.
    /// </summary>
    [Theory]
    [InlineData("a: 1\n\n", 0, "a: 1\n")]
    [InlineData("a: 1\n\n\n\n", 0, "a: 1\n")]
    [InlineData("a: 1\n\n\n\n", 1, "a: 1\n\n")]
    [InlineData("a: 1\n\n\n\n", 3, "a: 1\n\n\n\n")]
    [InlineData("a: 1\r\n\r\n\r\n", 1, "a: 1\r\n\r\n")]
    [InlineData("a: 1\n\n\n\n", 2, "a: 1\n\n\n")]
    public void EmptyLinesRule_Analyze_EndRun_IsCutToMaxEnd(string text, int maxEnd, string expected)
    {
        // Arrange: blank lines at the end of the document

        // Act: analyze with the given limit for the end (the maximum of two is not what limits here)
        var fixes = Analyze(text, ("max-end", maxEnd), ("max", 5));

        // Assert: the end run is cut to the limit
        Assert.Equal(expected, RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates the documents of nothing but blank lines: the one with a single terminator is accepted, the
    ///     others are cut to the end limit.
    /// </summary>
    [Theory]
    [InlineData("", 0, "")]
    [InlineData("\n", 0, "\n")]
    [InlineData("\n\n", 0, "")]
    [InlineData("\n\n\n", 0, "")]
    [InlineData("\n\n\n", 1, "\n")]
    [InlineData("\r\n\r\n", 0, "")]
    public void EmptyLinesRule_Analyze_OnlyBlankLines_AreCutToTheEndLimit(string text, int maxEnd, string expected)
    {
        // Arrange: a document of blank lines only

        // Act: analyze
        var fixes = Analyze(text, ("max-end", maxEnd));

        // Assert: the text after the fix
        Assert.Equal(expected, RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that a document without a too long run, with lines of spaces, or with a final line that has
    ///     no terminator has no fix.
    /// </summary>
    [Theory]
    [InlineData("a: 1\n\nb: 2\n")]
    [InlineData("a: 1\n\n\nb: 2\n")]
    [InlineData("a: 1\n  \n  \n  \n  \nb: 2\n")]
    [InlineData("a: 1\n\n\nb: 2")]
    [InlineData("")]
    public void EmptyLinesRule_Analyze_NoRunTooLong_ReturnsNoFixes(string text)
    {
        // Arrange: a text with at most two blank lines in a row, or with lines that are not blank

        // Act: analyze with the defaults
        var fixes = Analyze(text);

        // Assert: nothing
        Assert.Empty(fixes);
    }

    /// <summary>
    ///     Validates that terminators of both kinds in one run are counted together and cut from the end.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Analyze_MixedTerminatorsInRun_AreCutFromTheEnd()
    {
        // Arrange: a run of three blank lines with a line feed, a pair, and a line feed
        const string text = "a: 1\r\n\n\r\n\nb: 2\r\n";

        // Act: analyze with the defaults
        var fixes = Analyze(text);

        // Assert: the terminator of the last blank line goes
        Assert.Equal("a: 1\r\n\n\r\nb: 2\r\n", RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that several runs get one fix each.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Analyze_SeveralRuns_HaveOneFixEach()
    {
        // Arrange: two long runs, one run within the limit between them, and one at the end
        var text = Yaml.Lines("a: 1", string.Empty, string.Empty, string.Empty, "b: 2", string.Empty, "c: 3", string.Empty, string.Empty, string.Empty, string.Empty, "d: 4", string.Empty, string.Empty);

        // Act: analyze
        var fixes = Analyze(text);

        // Assert: three findings (two inside, one at the end), all fixable, and the result complies
        Assert.Equal([4, 11, 14], fixes.Select(f => f.Finding.Line));
        Assert.All(fixes, f => Assert.True(f.IsFixable));
        Assert.Equal(Yaml.Lines("a: 1", string.Empty, string.Empty, "b: 2", string.Empty, "c: 3", string.Empty, string.Empty, "d: 4"), RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates the contract of a fixable rule: layout phase, no relaxation, and null arguments rejected.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Analyze_Contract_PhaseRelaxationAndNullArguments()
    {
        // Arrange: the rule and a document
        var rule = RuleFixing.Create(EmptyLinesRule.Descriptor);
        var document = SourceDocument.Create("a: 1\n");

        // Act and assert: phase, relaxation, and the named null arguments
        Assert.Equal(FixPhase.Layout, rule.Phase);
        Assert.Equal(DataRelaxation.None, rule.Relaxation);
        Assert.Equal(RuleFixability.Partial, EmptyLinesRule.Descriptor.Fixability);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Analyze(null!, FixContext.Default)).ParamName);
        Assert.Equal("context", Assert.Throws<ArgumentNullException>(() => rule.Analyze(document, null!)).ParamName);
    }

    /// <summary>
    ///     Validates that the fix removes the surplus blank lines wherever the data allows it.
    /// </summary>
    [Theory]
    [InlineData("a: 1\n\n\n\nb: 2\n", "a: 1\n\n\nb: 2\n")]
    [InlineData("a: 1\r\n\r\n\r\n\r\nb: 2\r\n", "a: 1\r\n\r\n\r\nb: 2\r\n")]
    [InlineData("\n\na: 1\n", "a: 1\n")]
    [InlineData("a: 1\n\n\n", "a: 1\n")]
    [InlineData("a: 1\n\n\n\n---\n\n\n\nb: 2\n", "a: 1\n\n\n---\n\n\nb: 2\n")]
    [InlineData("a: [1,\n\n\n\n  2]\n", "a: [1,\n\n\n  2]\n")]
    [InlineData("# one\n\n\n\n# two\n", "# one\n\n\n# two\n")]
    [InlineData("a: |\n  x\n\n\n", "a: |\n  x\n")]
    [InlineData("", "")]
    public void EmptyLinesRule_Fix_SurplusBlankLines_AreRemoved(string text, string expected)
    {
        // Arrange: documents with runs in the middle, at the start, at the end, in documents, flows, and comments

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(text, "empty-lines");

        // Assert: the runs are cut to the limit, and nothing remains
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
        Assert.Empty(fixedFile.RefusedFixes);
    }

    /// <summary>
    ///     Validates that the options are used by the fix end to end.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Fix_Options_AreHonored()
    {
        // Arrange: a run of three blank lines at the start, in the middle, and at the end
        var text = Yaml.Lines(string.Empty, string.Empty, string.Empty, "a: 1", string.Empty, string.Empty, string.Empty, "b: 2", string.Empty, string.Empty, string.Empty);

        // Act: fix with one blank line allowed at the start, three in the middle, and two at the end
        var fixedFile = FixSupport.FixOnly(text, "empty-lines", RuleFixing.Int("max-start", 1), RuleFixing.Int("max", 3), RuleFixing.Int("max-end", 2));

        // Assert: the start run and the end run are cut, the middle run is within its limit
        Assert.Equal(Yaml.Lines(string.Empty, "a: 1", string.Empty, string.Empty, string.Empty, "b: 2", string.Empty, string.Empty), fixedFile.FixedText);
    }

    /// <summary>
    ///     Validates that blank lines that are part of the value of a scalar are refused and reported with the
    ///     reason, and that the scalar keeps its style: literal and folded blocks (inside, leading, and kept at the
    ///     end by <c>+</c>) and multi-line plain and quoted scalars.
    /// </summary>
    [Theory]
    [InlineData("a: |\n  x\n\n\n\n  y\nb: 1\n", ScalarTextFixer.ReasonBlockBlankLines)]
    [InlineData("a: >\n  x\n\n\n\n  y\nb: 1\n", ScalarTextFixer.ReasonBlockBlankLines)]
    [InlineData("a: |\n\n\n\n  x\n", ScalarTextFixer.ReasonBlockBlankLines)]
    [InlineData("a: |+\n  x\n\n\n\n", ScalarTextFixer.ReasonBlockBlankLines)]
    [InlineData("a: |+\n  x\n\n\n\nb: 1\n", ScalarTextFixer.ReasonBlockBlankLines)]
    [InlineData("a: >+\n  x\n\n\n\n", ScalarTextFixer.ReasonBlockBlankLines)]
    [InlineData("a: |\r\n  x\r\n\r\n\r\n\r\n  y\r\n", ScalarTextFixer.ReasonBlockBlankLines)]
    [InlineData("a: 'x\n\n\n\n  y'\n", ScalarTextFixer.ReasonScalarBlankLines)]
    [InlineData("a: \"x\n\n\n\n  y\"\n", ScalarTextFixer.ReasonScalarBlankLines)]
    [InlineData("a: x\n\n\n\n  y\n", ScalarTextFixer.ReasonScalarBlankLines)]
    public void EmptyLinesRule_Fix_BlankLinesInsideScalar_AreRefusedAndReported(string text, string reason)
    {
        // Arrange: a run of three blank lines that is part of the value of a scalar

        // Act: fix with only this rule enabled (the shared checks verify that the data is unchanged)
        var fixedFile = FixSupport.FixOnly(text, "empty-lines");

        // Assert: the text is as it was (so the style is kept), and the run is refused with the reason and remains
        Assert.Equal(text, fixedFile.FixedText);
        var refused = Assert.Single(fixedFile.RefusedFixes);
        Assert.Equal("empty-lines", refused.RuleId);
        Assert.Equal(reason, refused.Reason);
        var remaining = Assert.Single(fixedFile.RemainingProblems);
        Assert.Equal((refused.Line, refused.Column), (remaining.Line, remaining.Column));
        Assert.Empty(fixedFile.AppliedFixes);
    }

    /// <summary>
    ///     Validates the one place where blank lines of a block scalar can go: after a clipped or stripped block.
    /// </summary>
    [Theory]
    [InlineData("a: |\n  x\n\n\n\nb: 1\n", "a: |\n  x\n\n\nb: 1\n")]
    [InlineData("a: >\n  x\n\n\n\nb: 1\n", "a: >\n  x\n\n\nb: 1\n")]
    [InlineData("a: |-\n  x\n\n\n\nb: 1\n", "a: |-\n  x\n\n\nb: 1\n")]
    [InlineData("a: >-\n  x\n\n\n\n", "a: >-\n  x\n")]
    [InlineData("a: |2\n  x\n\n\n\n", "a: |2\n  x\n")]
    public void EmptyLinesRule_Fix_BlankLinesAfterAClippedOrStrippedBlock_AreRemovedAndTheStyleIsKept(string text, string expected)
    {
        // Arrange: a block whose chomping drops the blank lines that follow its text

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "empty-lines");

        // Assert: the surplus lines are removed, the block keeps its indicator, and nothing remains
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RefusedFixes);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that a document with a run outside any scalar and a run inside a block scalar fixes the first
    ///     and refuses the second.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Fix_RunOutsideAndRunInsideABlock_AreFixedAndRefusedApart()
    {
        // Arrange: three blank lines between two keys, and three blank lines inside a literal block
        const string text = "a: 1\n\n\n\nb: |\n  x\n\n\n\n  y\n";

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "empty-lines");

        // Assert: the first run is cut to two lines, the second is refused and the block is as it was
        Assert.Equal("a: 1\n\n\nb: |\n  x\n\n\n\n  y\n", fixedFile.FixedText);
        Assert.Equal(["empty-lines"], fixedFile.AppliedFixes.Select(f => f.RuleId));
        var refused = Assert.Single(fixedFile.RefusedFixes);
        Assert.Equal(ScalarTextFixer.ReasonBlockBlankLines, refused.Reason);
    }

    /// <summary>
    ///     Validates the reason that is given for a refused run of blank lines at the rule level.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Analyze_BlankLinesInsideABlockScalar_HaveNoFixAndAReason()
    {
        // Arrange: a literal block with three blank lines inside
        const string text = "a: |\n  x\n\n\n\n  y\n";

        // Act: analyze
        var fix = Assert.Single(RuleFixing.Analyze(EmptyLinesRule.Descriptor, text));

        // Assert: no edits and the reason
        Assert.False(fix.IsFixable);
        Assert.Equal(ScalarTextFixer.ReasonBlockBlankLines, fix.Reason);
    }

    /// <summary>
    ///     Validates that blank lines after a clipped block scalar are not part of its value and so are removed,
    ///     while the ones of a scalar that keeps them are refused.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Fix_BlankLinesBetweenBlockScalarAndNextKey_AreRemoved()
    {
        // Arrange: a clipped literal scalar followed by blank lines and a key
        const string text = "a: |\n  x\n\n\n\nb: 1\n";

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "empty-lines");

        // Assert: the clip chomping drops the blank lines from the value, so they can be cut
        Assert.Equal("a: |\n  x\n\n\nb: 1\n", fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that a rule that is disabled by a directive does not touch the blank lines of the region.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Fix_DisabledByDirective_IsNotFixedInTheDisabledRegion()
    {
        // Arrange: long runs before, inside, and after a region where the rule is disabled
        var text = Yaml.Lines(
            "a: 1",
            string.Empty,
            string.Empty,
            string.Empty,
            "# yamllint disable rule:empty-lines",
            "b: 2",
            string.Empty,
            string.Empty,
            string.Empty,
            "# yamllint enable rule:empty-lines",
            "c: 3",
            string.Empty,
            string.Empty,
            string.Empty,
            "d: 4");

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "empty-lines");

        // Assert: the run in the region stays
        Assert.Equal(
            Yaml.Lines("a: 1", string.Empty, string.Empty, "# yamllint disable rule:empty-lines", "b: 2", string.Empty, string.Empty, string.Empty, "# yamllint enable rule:empty-lines", "c: 3", string.Empty, string.Empty, "d: 4"),
            fixedFile.FixedText);
    }

    /// <summary>
    ///     Validates that a document with a syntax error is not changed.
    /// </summary>
    [Fact]
    public void EmptyLinesRule_Fix_SyntaxError_LeavesTheTextUnchanged()
    {
        // Arrange: blank lines and an unclosed flow sequence
        var text = Yaml.Lines("a: [1, 2", string.Empty, string.Empty, string.Empty, "b: 2");

        // Act: fix
        var fixedFile = FixSupport.FixOnly(text, "empty-lines");

        // Assert: unchanged
        Assert.Equal(text, fixedFile.FixedText);
    }
}
