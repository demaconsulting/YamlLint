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
///     Unit tests for <see cref="LineLengthRule"/> and <see cref="InlineMappingScanner"/>.
/// </summary>
/// <remarks>
///     Long lines are built with <see cref="string"/> constructors so that their length is explicit in the test
///     code. The examples with a long URL follow the documentation of yamllint.
/// </remarks>
public class LineLengthRuleTests
{
    /// <summary>
    ///     A long URL without a space, longer than the limit of 60 that the documentation examples use.
    /// </summary>
    private const string LongUrl = "http://localhost/very/very/very/very/very/very/very/very/long/url";

    /// <summary>
    ///     Creates the rule from the given options.
    /// </summary>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The rule.</returns>
    private static ILintRule CreateRule(params (string Name, OptionValue Value)[] options) =>
        LineLengthRule.Descriptor.Create(options.ToDictionary(o => o.Name, o => o.Value)).Rule!;

    /// <summary>
    ///     Checks a text with a rule created from the given options.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string text, params (string Name, OptionValue Value)[] options) =>
        [.. CreateRule(options).Check(SourceDocument.Create(text))];

    /// <summary>
    ///     Builds the option that sets <c>max</c>.
    /// </summary>
    /// <param name="max">The limit.</param>
    /// <returns>The option as a pair.</returns>
    private static (string, OptionValue) Max(int max) => ("max", OptionValue.Integer(max));

    /// <summary>
    ///     Builds a boolean option.
    /// </summary>
    /// <param name="name">The option name.</param>
    /// <param name="value">The value.</param>
    /// <returns>The option as a pair.</returns>
    private static (string, OptionValue) Flag(string name, bool value) => (name, OptionValue.Boolean(value));

    /// <summary>
    ///     Validates that lines up to the limit have no findings and a line one character over is reported at
    ///     the column after the limit, with the default limit of 80.
    /// </summary>
    [Fact]
    public void LineLengthRule_Check_DefaultLimit_ReportsLinesOverEighty()
    {
        // Arrange: a line of exactly 80 characters and one of 81 characters that contain spaces
        var atLimit = "a " + new string('b', 78);
        var overLimit = "a " + new string('b', 79);
        var text = Yaml.Lines(atLimit, overLimit);

        // Act: check with no options
        var findings = Check(text);

        // Assert: only the second line is reported, at column 81
        Assert.Equal([new RuleFinding(2, 81, "line too long (81 > 80 characters)")], findings);
    }

    /// <summary>
    ///     Validates the boundary of the limit for several values of the option <c>max</c>, including zero.
    /// </summary>
    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(0, 2, true)]
    [InlineData(1, 1, false)]
    [InlineData(1, 3, true)]
    [InlineData(10, 10, false)]
    [InlineData(10, 11, true)]
    [InlineData(120, 120, false)]
    [InlineData(120, 121, true)]
    public void LineLengthRule_Check_MaxBoundary_IsInclusive(int max, int length, bool expectFinding)
    {
        // Arrange: a line of the given length that contains a space when it is long enough (so that it cannot be a
        // single word)
        var line = length < 2 ? new string('a', length) : "a " + new string('b', length - 2);

        // Act: check with the limit
        var findings = Check(Yaml.Lines(line), Max(max));

        // Assert: a line is reported only when it is longer than the limit, at the column after the limit
        if (expectFinding)
        {
            Assert.Equal([new RuleFinding(1, max + 1, $"line too long ({length} > {max} characters)")], findings);
        }
        else
        {
            Assert.Empty(findings);
        }
    }

    /// <summary>
    ///     Validates that a long word, such as a URL, is accepted by default, also after a comment or a sequence
    ///     marker or on a line of its own.
    /// </summary>
    [Theory]
    [InlineData("    " + LongUrl)]
    [InlineData("- " + LongUrl)]
    [InlineData("  - " + LongUrl)]
    [InlineData("# " + LongUrl)]
    [InlineData("### " + LongUrl)]
    [InlineData("  #" + LongUrl)]
    [InlineData(LongUrl)]
    public void LineLengthRule_Check_NonBreakableWord_AcceptedByDefault(string line)
    {
        // Arrange: a line that is one long word, possibly after a marker
        var text = Yaml.Lines(line);

        // Act: check with a limit of 60 and the default options
        var findings = Check(text, Max(60));

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the same long word is reported when non-breakable words are not allowed.
    /// </summary>
    [Fact]
    public void LineLengthRule_Check_NonBreakableWordsDisabled_ReportsLongWord()
    {
        // Arrange: a nested long URL as in the documentation
        var text = Yaml.Lines("this:", "  is:", "    - a:", "        " + LongUrl);

        // Act: check with non-breakable words disallowed
        var findings = Check(text, Max(60), Flag("allow-non-breakable-words", false));

        // Assert: the URL line is reported with its length
        var finding = Assert.Single(findings);
        Assert.Equal(4, finding.Line);
        Assert.Equal(61, finding.Column);
        Assert.Equal($"line too long ({8 + LongUrl.Length} > 60 characters)", finding.Message);
    }

    /// <summary>
    ///     Validates that a long line with spaces in its text is reported although non-breakable words are allowed.
    /// </summary>
    [Fact]
    public void LineLengthRule_Check_SpacesInsideLongLine_IsReported()
    {
        // Arrange: a sequence entry with a long text that could be split
        const string line = "- this line is far too long but could be easily split into two shorter lines of text";
        var text = Yaml.Lines(line);

        // Act: check with a limit of 60
        var findings = Check(text, Max(60));

        // Assert: reported
        Assert.Equal([new RuleFinding(1, 61, $"line too long ({line.Length} > 60 characters)")], findings);
    }

    /// <summary>
    ///     Validates how far the marker skip goes, as yamllint does: only the marker and one more character are
    ///     skipped, so spaces after that still count as spaces inside the line.
    /// </summary>
    [Theory]
    [InlineData("-   " + LongUrl, true)]
    [InlineData("-" + LongUrl, false)]
    [InlineData("#   " + LongUrl, true)]
    [InlineData("#" + LongUrl, false)]
    [InlineData("  " + LongUrl + " tail", true)]
    public void LineLengthRule_Check_MarkerSkip_FollowsYamllint(string line, bool expectFinding)
    {
        // Arrange: a long line whose spaces are in different places
        var text = Yaml.Lines(line);

        // Act: check with a limit of 60
        var findings = Check(text, Max(60));

        // Assert: a space after the skipped part makes the line reportable
        Assert.Equal(expectFinding, findings.Count == 1);
    }

    /// <summary>
    ///     Validates that a line of only spaces that is too long is reported even when non-breakable words are
    ///     allowed.
    /// </summary>
    [Fact]
    public void LineLengthRule_Check_OnlySpaces_IsReported()
    {
        // Arrange: a line of 100 spaces
        var text = Yaml.Lines(Yaml.Spaces(100));

        // Act: check with the default options
        var findings = Check(text);

        // Assert: reported
        Assert.Equal([new RuleFinding(1, 81, "line too long (100 > 80 characters)")], findings);
    }

    /// <summary>
    ///     Validates that a mapping entry with a long value is reported unless inline mappings are allowed.
    /// </summary>
    [Fact]
    public void LineLengthRule_Check_InlineMapping_ReportedUnlessAllowed()
    {
        // Arrange: the entry from the documentation
        var text = Yaml.Lines("- foobar: " + LongUrl);

        // Act: check with the defaults and with inline mappings allowed
        var byDefault = Check(text, Max(60));
        var allowed = Check(text, Max(60), Flag("allow-non-breakable-inline-mappings", true));

        // Assert: reported by default, accepted when allowed
        Assert.Single(byDefault);
        Assert.Empty(allowed);
    }

    /// <summary>
    ///     Validates that allowing inline mappings implies allowing non-breakable words.
    /// </summary>
    [Fact]
    public void LineLengthRule_Check_InlineMappingsImplyWords_AcceptsPlainWord()
    {
        // Arrange: a plain long word, and non-breakable words explicitly disallowed
        var text = Yaml.Lines("    " + LongUrl);

        // Act: check with inline mappings allowed and words disallowed
        var findings = Check(
            text,
            Max(60),
            Flag("allow-non-breakable-words", false),
            Flag("allow-non-breakable-inline-mappings", true));

        // Assert: the word is accepted
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates which lines the recognition of inline mappings accepts.
    /// </summary>
    [Theory]
    [InlineData("key: " + LongUrl, true)]
    [InlineData("  - - key: " + LongUrl, true)]
    [InlineData("long key with spaces: " + LongUrl, true)]
    [InlineData("'quoted key': " + LongUrl, true)]
    [InlineData("\"quoted key\": " + LongUrl, true)]
    [InlineData("key: \"" + LongUrl + "\"", true)]
    [InlineData("key: '" + LongUrl + "'", true)]
    [InlineData("key: " + LongUrl + " # comment", false)]
    [InlineData("key: \"quoted value with spaces " + LongUrl + "\"", false)]
    [InlineData("key: &anchor " + LongUrl, false)]
    [InlineData("key: [" + LongUrl + ", other]", false)]
    [InlineData("key: !!str " + LongUrl, false)]
    [InlineData("- text without any mapping but long enough to need more than sixty characters", false)]
    public void LineLengthRule_Check_InlineMappingForms_AcceptedOrReported(string line, bool accepted)
    {
        // Arrange: a long line of the given form
        var text = Yaml.Lines(line);

        // Act: check with a limit of 60 and inline mappings allowed
        var findings = Check(text, Max(60), Flag("allow-non-breakable-inline-mappings", true));

        // Assert: accepted forms have no findings, the others are reported
        Assert.Equal(!accepted, findings.Count == 1);
    }

    /// <summary>
    ///     Validates that a double-quoted value with an escape sequence that YAML does not define is not treated
    ///     as a non-breakable inline mapping, so that the long line is still reported.
    /// </summary>
    [Fact]
    public void LineLengthRule_Check_InvalidEscapeInQuotedValue_StillReportsLongLine()
    {
        // Arrange: a long line whose double-quoted value has an invalid escape, and a valid one for comparison
        var invalid = Yaml.Lines("key: \"\\q" + new string('x', 80) + "\"");
        var valid = Yaml.Lines("key: \"\\n" + new string('x', 80) + "\"");

        // Act: check both with a limit of 60 and inline mappings allowed
        var invalidFindings = Check(invalid, Max(60), Flag("allow-non-breakable-inline-mappings", true));
        var validFindings = Check(valid, Max(60), Flag("allow-non-breakable-inline-mappings", true));

        // Assert: the invalid escape does not hide the finding; the valid escape is accepted as before
        Assert.Single(invalidFindings);
        Assert.Empty(validFindings);
    }

    /// <summary>
    ///     Validates the recognition of a block mapping entry with a value that has no space, directly.
    /// </summary>
    [Theory]
    [InlineData("key: value", true)]
    [InlineData("key : value", true)]
    [InlineData("key  :   value", true)]
    [InlineData("- key: value", true)]
    [InlineData("  - - key: value", true)]
    [InlineData("a b c: value", true)]
    [InlineData("'quoted key': value", true)]
    [InlineData("\"quoted key\": value", true)]
    [InlineData("key: 'quoted'", true)]
    [InlineData("key: 'it''s'", true)]
    [InlineData("key: \"a\\\"b\"", true)]
    [InlineData("key: \"a\\nb\\t\\x41\\u00e9\\U0001F600\\\\\"", true)]
    [InlineData("key: \"\\q\"", false)]
    [InlineData("key: \"a\\qb\"", false)]
    [InlineData("key: \"\\x4\"", false)]
    [InlineData("key: \"\\xZZ\"", false)]
    [InlineData("key: \"\\u12\"", false)]
    [InlineData("key: \"\\\"", false)]
    [InlineData("key: 'a\\qb'", true)]
    [InlineData("key: 'quoted value'", false)]
    [InlineData("key: 'unterminated", false)]
    [InlineData("key: \"unterminated", false)]
    [InlineData("'unterminated: value", false)]
    [InlineData("key: value with space", false)]
    [InlineData("key: value #comment", false)]
    [InlineData("key:", false)]
    [InlineData("key: ", false)]
    [InlineData("key:value", false)]
    [InlineData("key: &anchor", false)]
    [InlineData("key: *alias", false)]
    [InlineData("key: !!str", false)]
    [InlineData("key: [a,b]", false)]
    [InlineData("key: {a: 1}", false)]
    [InlineData("key: |", false)]
    [InlineData("key: >", false)]
    [InlineData("key: # comment", false)]
    [InlineData("key: - value", false)]
    [InlineData("# comment: value", false)]
    [InlineData("- value", false)]
    [InlineData("? complex: value", false)]
    [InlineData("a b #c: value", false)]
    [InlineData("- ", false)]
    [InlineData("-", false)]
    [InlineData("   ", false)]
    [InlineData("", false)]
    public void LineLengthRule_InlineMappingScanner_Forms_AreRecognized(string line, bool expected)
    {
        // Arrange: the line is given by the data

        // Act: ask the scanner
        var recognized = InlineMappingScanner.HasNonBreakableValue(line);

        // Assert: only a block mapping entry with a scalar value without spaces is recognized
        Assert.Equal(expected, recognized);
    }

    /// <summary>
    ///     Validates that characters outside the Basic Multilingual Plane count once toward the limit.
    /// </summary>
    [Fact]
    public void LineLengthRule_Check_AstralCharacters_CountOnceEach()
    {
        // Arrange: 80 characters that each take two UTF-16 units but are one code point, with a space inside,
        // and one more character
        var emoji = char.ConvertFromUtf32(0x1F600);
        var atLimit = emoji + " " + string.Concat(Enumerable.Repeat(emoji, 78));
        var overLimit = atLimit + emoji;
        var text = Yaml.Lines(atLimit, overLimit);

        // Act: check with the default limit
        var findings = Check(text);

        // Assert: the 80-character line passes and the 81-character line is reported
        Assert.Equal(159, atLimit.Length);
        Assert.Equal([new RuleFinding(2, 81, "line too long (81 > 80 characters)")], findings);
    }

    /// <summary>
    ///     Validates that the line terminator is not part of the length, for both terminator kinds.
    /// </summary>
    [Fact]
    public void LineLengthRule_Check_Terminators_AreNotCounted()
    {
        // Arrange: lines of exactly 80 characters ending with line feed and with carriage return and line feed
        var line = "a " + new string('b', 78);

        // Act: check both documents
        var lf = Check(Yaml.Lines(line, line));
        var crlf = Check(Yaml.LinesCrlf(line, line));

        // Assert: nothing is reported
        Assert.Empty(lf);
        Assert.Empty(crlf);
    }

    /// <summary>
    ///     Validates that several long lines are reported in line order with their own lengths.
    /// </summary>
    [Fact]
    public void LineLengthRule_Check_SeveralLongLines_ReportsEachInOrder()
    {
        // Arrange: three lines of which the first and the third are too long for a limit of 5
        var text = Yaml.Lines("a b c d", "a b", "e f g h i");

        // Act: check with a limit of 5
        var findings = Check(text, Max(5));

        // Assert: two findings in line order
        Assert.Equal(
            [new RuleFinding(1, 6, "line too long (7 > 5 characters)"), new RuleFinding(3, 6, "line too long (9 > 5 characters)")],
            findings);
    }

    /// <summary>
    ///     Validates that the last line without a terminator is checked, and that the empty text has no findings.
    /// </summary>
    [Fact]
    public void LineLengthRule_Check_LastLineWithoutTerminatorAndEmptyText_AreHandled()
    {
        // Arrange: a document whose last line is too long and has no terminator
        var text = Yaml.LinesWithoutFinalNewline("a", "b c d e f");

        // Act: check with a limit of 4, and the empty text
        var findings = Check(text, Max(4));
        var empty = Check(string.Empty);

        // Assert: the last line is reported and the empty text is not
        Assert.Equal([new RuleFinding(2, 5, "line too long (9 > 4 characters)")], findings);
        Assert.Empty(empty);
    }

    /// <summary>
    ///     Validates the defaults when no option is set and that each option is accepted.
    /// </summary>
    [Fact]
    public void LineLengthRule_Create_NoOptionsAndValidOptions_CreatesRule()
    {
        // Arrange: no options and all three options
        var none = new Dictionary<string, OptionValue>();
        var all = new Dictionary<string, OptionValue>
        {
            ["max"] = OptionValue.Integer(120),
            ["allow-non-breakable-words"] = OptionValue.Boolean(false),
            ["allow-non-breakable-inline-mappings"] = OptionValue.Boolean(true)
        };

        // Act: create the rule both ways
        var withDefaults = LineLengthRule.Descriptor.Create(none);
        var withOptions = LineLengthRule.Descriptor.Create(all);

        // Assert: both are created with the identifier and without problems
        Assert.Equal("line-length", withDefaults.Rule?.Id);
        Assert.Equal("line-length", LineLengthRule.Descriptor.Id);
        Assert.Empty(withDefaults.Problems);
        Assert.Equal("line-length", withOptions.Rule?.Id);
        Assert.Empty(withOptions.Problems);
    }

    /// <summary>
    ///     Validates that invalid values and unknown options are reported together.
    /// </summary>
    [Fact]
    public void LineLengthRule_Create_InvalidOptions_ReportsEveryProblem()
    {
        // Arrange: a negative limit, a boolean option of the wrong kind, and an unknown option
        var options = new Dictionary<string, OptionValue>
        {
            ["max"] = OptionValue.Integer(-1),
            ["allow-non-breakable-words"] = OptionValue.Text("yes"),
            ["width"] = OptionValue.Integer(5)
        };
        var wrongKind = new Dictionary<string, OptionValue> { ["max"] = OptionValue.Text("long") };

        // Act: create the rule from both
        var creation = LineLengthRule.Descriptor.Create(options);
        var second = LineLengthRule.Descriptor.Create(wrongKind);

        // Assert: no rule, and every option is named
        Assert.Null(creation.Rule);
        Assert.Equal(["width", "max", "allow-non-breakable-words"], creation.Problems.Select(p => p.OptionName));
        Assert.Null(second.Rule);
        Assert.Equal("max", Assert.Single(second.Problems).OptionName);
    }

    /// <summary>
    ///     Validates that a null document is rejected immediately.
    /// </summary>
    [Fact]
    public void LineLengthRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: the rule
        var rule = CreateRule();

        // Act and assert: the call itself throws
        Assert.Throws<ArgumentNullException>(() => rule.Check(null!));
        Assert.Throws<ArgumentNullException>(() => InlineMappingScanner.HasNonBreakableValue(null!));
    }
}
