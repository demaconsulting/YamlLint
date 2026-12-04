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

using DemaConsulting.YamlLint.Configuration;
using DemaConsulting.YamlLint.Fixing;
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
    [InlineData("key: {a: 1}", true)]
    [InlineData("key: {a: b c}", false)]
    [InlineData("key: {a: [x, y]}", false)]
    [InlineData("key: [{a: b}]", true)]
    [InlineData("key: [{a: b c}]", false)]
    [InlineData("key: [a: b]", true)]
    [InlineData("key: {a: {b: c}}", true)]
    [InlineData("key: {a: {b: c d}}", false)]
    [InlineData("key: {'a': b}", true)]
    [InlineData("key: {a: 'b'}", true)]
    [InlineData("key: {a: 'b c'}", false)]
    [InlineData("key: {a: &x b}", false)]
    [InlineData("key: {a: *b}", false)]
    [InlineData("key: {a: , b: c}", true)]
    [InlineData("key: {a: }", false)]
    [InlineData("key: {a:b}", false)]
    [InlineData("key: {a: b # c", false)]
    [InlineData("key: [{'Value': '\"{}\"'.format(v['V'])}],", true)]
    [InlineData("key: {a: 'unterminated}", false)]
    [InlineData("key: [", false)]
    [InlineData("key: |", true)]
    [InlineData("key: >", true)]
    [InlineData("key: |-", true)]
    [InlineData("key: >+", true)]
    [InlineData("key: |2", true)]
    [InlineData("key: |2-", true)]
    [InlineData("key: >-2", true)]
    [InlineData("key: {{ include \"x\" (dict \"a\" . \"c\" \"d\") }}:9095", false)]
    [InlineData("key: {{ a }}:9095", false)]
    [InlineData("key: {a: b}:9095", true)]
    [InlineData("key: {a: b}", true)]
    [InlineData("key: {a: b} c", false)]
    [InlineData("key: [a, {b: c}]", true)]
    [InlineData("key: [a, {b: c}, d e]", false)]
    [InlineData("key: [[a: b]]", true)]
    [InlineData("key: {a: [b: c]}", true)]
    [InlineData("key: {a: [b, c]}x", false)]
    [InlineData("key: {a: b}}:c", true)]
    [InlineData("a: {b: c}, d: e", false)]
    [InlineData("a: [{b: c}, {d: e f}]", false)]
    [InlineData("- {a: b}", false)]
    [InlineData("- [a, b]", false)]
    [InlineData("a: {b: 'c d'}", false)]
    [InlineData("a: {b: \"c\"}d", true)]
    [InlineData("a: |-", true)]
    [InlineData("a: >2", true)]
    [InlineData("x: {y: z}#c", true)]
    [InlineData("x: {y: z} #c", false)]
    [InlineData("x: {y: z}  ", false)]
    [InlineData("x: {y:z}", false)]
    [InlineData("x: {\"y\":z}", true)]
    [InlineData("x: {\"y\": z}", true)]
    [InlineData("x: {\"y\": \"z z\"}", false)]
    [InlineData("x: {? y: z}", true)]
    [InlineData("x: {y: ?z}", false)]
    [InlineData("x: {y: !t z}", false)]
    [InlineData("x: {y: &a z}", false)]
    [InlineData("x: {y: *a}", false)]
    [InlineData("x: {y: |z}", false)]
    [InlineData("x: {y: -z}", true)]
    [InlineData("x: {y: - z}", false)]
    [InlineData("x: {y: -}", true)]
    [InlineData("key: | # comment", false)]
    [InlineData("key: |--", false)]
    [InlineData("key: |12", false)]
    [InlineData("key: |x", false)]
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

    /// <summary>
    ///     Analyzes a text with a rule created from the given options and the given fix context.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="context">The fix context.</param>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The fixes.</returns>
    private static List<RuleFix> Analyze(string text, FixContext context, params (string Name, OptionValue Value)[] options) =>
        RuleFixing.Analyze(LineLengthRule.Descriptor, text, context, options);

    /// <summary>
    ///     Fixes a text with only this rule enabled, checks that nothing is refused and nothing remains, and
    ///     returns the fixed text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="max">The limit of the line length.</param>
    /// <param name="options">More options as pairs of name and value.</param>
    /// <returns>The fixed text.</returns>
    private static string FixedLines(string text, int max, params (string Name, OptionValue Value)[] options)
    {
        var fixedFile = FixSupport.FixOnly(text, "line-length", [Max(max), .. options]);
        Assert.Empty(fixedFile.RemainingProblems);
        Assert.Empty(fixedFile.RefusedFixes);
        return fixedFile.FixedText;
    }

    /// <summary>
    ///     Fixes a text with only this rule enabled, checks that the text is unchanged, and returns the reasons of the
    ///     problems that remain, which are all problems of this rule that are not fixable.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="max">The limit of the line length.</param>
    /// <param name="options">More options as pairs of name and value.</param>
    /// <returns>The reasons that the run gives for the lines that it leaves, in line order.</returns>
    private static List<string> ReportedReasons(string text, int max, params (string Name, OptionValue Value)[] options)
    {
        var fixedFile = FixSupport.FixOnly(text, "line-length", [Max(max), .. options]);
        Assert.Equal(text, fixedFile.FixedText);
        Assert.NotEmpty(fixedFile.RemainingProblems);
        Assert.All(fixedFile.RemainingProblems, problem => Assert.Equal(("line-length", false), (problem.RuleId, problem.Fixable)));
        Assert.Equal(
            fixedFile.RemainingProblems.Select(problem => (problem.Line, problem.Column)),
            fixedFile.RefusedFixes.Select(refused => (refused.Line, refused.Column)));
        return [.. fixedFile.RefusedFixes.Select(refused => refused.Reason)];
    }

    /// <summary>
    ///     Validates which long lines have a fix and which have only a finding.
    /// </summary>
    [Theory]
    [InlineData("key: aaa bbb ccc ddd eee fff ggg hhh iii jjj\n", 20, true)]
    [InlineData("# aaa bbb ccc ddd eee fff ggg hhh\n", 20, true)]
    [InlineData("a: >\n  aaa bbb ccc ddd eee fff ggg hhh\n", 20, true)]
    [InlineData("a: |\n  aaa bbb ccc ddd eee fff ggg hhh iii\n", 20, false)]
    [InlineData("key: [aaa, bbb, ccc, ddd, eee, fff, ggg]\n", 20, true)]
    [InlineData("key: aaa # a long comment text here to exceed\n", 30, false)]
    [InlineData("key: 'aaa bbb ccc ddd eee fff ggg hhh iii jjj'\n", 20, true)]
    [InlineData("key: \"aaa bbb ccc ddd eee fff ggg hhh iii jjj\"\n", 20, true)]
    [InlineData("key: aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\n", 20, true)]
    [InlineData("averyveryverylongkeynamethatiswaytoolongforline: 1\n", 20, false)]
    [InlineData("averyveryverylongkeyname: aaa bbb ccc\n", 20, false)]
    [InlineData("key: *averyveryverylongaliasnamethatiswaytoolong\n", 20, false)]
    [InlineData("key: !averyveryverylongtagnamethatiswaytoolong aaa\n", 20, false)]
    [InlineData("a: | # c\n  aaa bbb ccc ddd eee fff ggg hhh iii\n", 20, false)]
    [InlineData("a: >\n  aaa bbb ccc\n  ddd eee fff ggg hhh\n", 20, true)]
    [InlineData("a: >\n  x\n    aaa bbb ccc ddd eee fff ggg hhh\n", 20, false)]
    [InlineData("# see https://example.com/aaaaaaaaaaaaaaaaaaaaaaaa for more\n", 20, true)]
    [InlineData("# - aaa bbb ccc ddd eee fff ggg hhh\n", 20, true)]
    [InlineData("# some_key: singleword_and_more_text_here\n", 20, true)]
    [InlineData("# - https://example.com/aaaaaaaaaaaaaaaaaaaaaaaa\n", 20, true)]
    [InlineData("#!/usr/bin/env some long interpreter line here\n", 20, false)]
    [InlineData("# yamllint disable rule:comments rule:colons rule:commas\n", 20, false)]
    public void LineLengthRule_Analyze_LongLine_IsFixableOrReportedOnly(string text, int max, bool fixable)
    {
        // Arrange: a document with one line that is longer than the limit

        // Act: analyze with the limit
        var fixes = Analyze(text, FixContext.Default, Max(max));

        // Assert: one finding, fixable or not
        var fix = Assert.Single(fixes);
        Assert.Equal(fixable, fix.IsFixable);
    }

    /// <summary>
    ///     Validates that lines within the limit, lines that the rule accepts, and the empty file have no fix.
    /// </summary>
    [Theory]
    [InlineData("key: aaa bbb\n", 20)]
    [InlineData("key:\n  aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\n", 20)]
    [InlineData("- https://example.com/aaaaaaaaaaaaaaaaaaaaaaaaaa\n", 20)]
    [InlineData("# aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\n", 20)]
    [InlineData("", 20)]
    public void LineLengthRule_Analyze_NothingTooLong_ReturnsNoFixes(string text, int max)
    {
        // Arrange: a document in which no line is reported

        // Act: analyze with the limit
        var fixes = Analyze(text, FixContext.Default, Max(max));

        // Assert: nothing
        Assert.Empty(fixes);
    }

    /// <summary>
    ///     Validates the exact edits of a plain scalar that is broken at spaces, in the line terminator of the
    ///     context.
    /// </summary>
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void LineLengthRule_Analyze_PlainScalar_BreaksAtTheSpaceThatKeepsTheLineWithinTheLimit(string newLine)
    {
        // Arrange: a line of 28 characters and a limit of 20
        const string text = "key: aaa bbb ccc ddd eee fff";

        // Act: analyze with a context that writes the given terminator
        var fix = Assert.Single(Analyze(text, new FixContext(newLine), Max(20)));

        // Assert: the space after "ddd" is replaced by the terminator and the indentation of the value
        Assert.Equal([TextEdit.Replace(20, 21, newLine + "  ")], fix.Edits);
    }

    /// <summary>
    ///     Validates the exact edits of a comment that is wrapped.
    /// </summary>
    [Fact]
    public void LineLengthRule_Analyze_OwnLineComment_ReplacesTheLinesOfTheParagraph()
    {
        // Arrange: a comment of 33 characters and a limit of 20
        var text = Yaml.Lines("# aaa bbb ccc ddd eee fff ggg hhh", "a: 1");

        // Act: analyze
        var fix = Assert.Single(Analyze(text, FixContext.Default, Max(20)));

        // Assert: one edit that replaces the line (without its terminator) by two lines
        Assert.Equal([TextEdit.Replace(0, 33, "# aaa bbb ccc ddd\n# eee fff ggg hhh")], fix.Edits);
    }

    /// <summary>
    ///     Validates that a line that is too long because of the comment behind its content has no edits, and a reason
    ///     that says that the comment stays on its line.
    /// </summary>
    [Fact]
    public void LineLengthRule_Analyze_InlineComment_HasNoEditsAndAReason()
    {
        // Arrange: content of eight characters followed by a comment, on a line of 45 characters
        var text = Yaml.Lines("key: aaa # a long comment text here to exceed");

        // Act: analyze with a limit of 30
        var fix = Assert.Single(Analyze(text, FixContext.Default, Max(30)));

        // Assert: no edit, a safe fix, and the reason for a comment that alone makes the line too long
        Assert.Empty(fix.Edits);
        Assert.Equal(FixSafety.Safe, fix.Safety);
        Assert.Equal(LineWrapPlanner.ReasonCommentOnly, fix.Reason);
    }

    /// <summary>
    ///     Validates that a long line in the content of a literal block scalar has no edits, and the reason that the
    ///     style of the value would have to change.
    /// </summary>
    [Fact]
    public void LineLengthRule_Analyze_LiteralScalarLine_HasNoEditsAndAReason()
    {
        // Arrange: a literal scalar with a line that is too long for a limit of 20
        var text = Yaml.Lines("a: |", "  aaa bbb ccc ddd eee fff ggg hhh iii");

        // Act: analyze
        var fix = Assert.Single(Analyze(text, FixContext.Default, Max(20)));

        // Assert: the literal reason, on line 2
        Assert.Empty(fix.Edits);
        Assert.Equal((2, LineWrapPlanner.ReasonLiteral), (fix.Finding.Line, fix.Reason));
    }

    /// <summary>
    ///     Validates that two long lines are independent fixes that can be applied together.
    /// </summary>
    [Fact]
    public void LineLengthRule_Analyze_TwoLongLines_HaveOneFixEach()
    {
        // Arrange: two mappings with long plain values
        var text = Yaml.Lines("a: aaa bbb ccc ddd eee fff", "b: ggg hhh iii jjj kkk lll");

        // Act: analyze and apply all edits
        var fixes = Analyze(text, FixContext.Default, Max(16));

        // Assert: both lines are reported, fixed, and the text is the combination
        Assert.Equal([1, 2], fixes.Select(f => f.Finding.Line));
        Assert.Equal(
            Yaml.Lines("a: aaa bbb ccc", "  ddd eee fff", "b: ggg hhh iii", "  jjj kkk lll"),
            RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that the options of the rule select the way of fixing: with long words not allowed, a word
    ///     that does not fit leaves the line with the reason that no break makes every line fit; by default the word
    ///     moves to the next line, where the rule accepts it.
    /// </summary>
    [Fact]
    public void LineLengthRule_Analyze_NonBreakableWordsNotAllowed_IsReportedWithTheBreakReason()
    {
        // Arrange: a value of one long word
        var text = Yaml.Lines("key: https://example.com/aaaaaaaaaaaaaaaaaaaaaaaaaa");

        // Act: analyze with the words not allowed, and with the default
        var notAllowed = Assert.Single(Analyze(text, FixContext.Default, Max(20), Flag("allow-non-breakable-words", false)));
        var moved = RuleFixing.Apply(text, Analyze(text, FixContext.Default, Max(20)));

        // Assert: no edit and the break reason, against moved to the next line
        Assert.Empty(notAllowed.Edits);
        Assert.Equal(LineWrapPlanner.ReasonCannotBreak, notAllowed.Reason);
        Assert.Equal("key:\n  https://example.com/aaaaaaaaaaaaaaaaaaaaaaaaaa\n", moved);
    }

    /// <summary>
    ///     Validates the contract of a fixable rule: wrapping phase, no relaxation, and null arguments rejected.
    /// </summary>
    [Fact]
    public void LineLengthRule_Analyze_Contract_PhaseRelaxationAndNullArguments()
    {
        // Arrange: the rule and a document
        var rule = RuleFixing.Create(LineLengthRule.Descriptor);
        var document = SourceDocument.Create("a: 1\n");

        // Act and assert: phase, relaxation, and the named null arguments
        Assert.Equal(FixPhase.Wrapping, rule.Phase);
        Assert.Equal(DataRelaxation.None, rule.Relaxation);
        Assert.Equal(RuleFixability.Partial, LineLengthRule.Descriptor.Fixability);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Analyze(null!, FixContext.Default)).ParamName);
        Assert.Equal("context", Assert.Throws<ArgumentNullException>(() => rule.Analyze(document, null!)).ParamName);
    }

    /// <summary>
    ///     Validates that comments on a line of their own are wrapped with their prefix and indentation, and that
    ///     the paragraph flows into the following lines.
    /// </summary>
    [Theory]
    [InlineData("# aaa bbb ccc ddd eee fff ggg hhh\na: 1\n", "# aaa bbb ccc ddd\n# eee fff ggg hhh\na: 1\n")]
    [InlineData("# aaa bbb ccc ddd eee fff ggg hhh\n# iii jjj\na: 1\n", "# aaa bbb ccc ddd\n# eee fff ggg hhh\n# iii jjj\na: 1\n")]
    [InlineData("a:\n  ## aaa bbb ccc ddd eee fff\n  b: 1\n", "a:\n  ## aaa bbb ccc ddd\n  ## eee fff\n  b: 1\n")]
    [InlineData("# aaa bbb ccc ddd eee fff ggg hhh\r\na: 1\r\n", "# aaa bbb ccc ddd\r\n# eee fff ggg hhh\r\na: 1\r\n")]
    [InlineData("# aaaaaaaaaaaaaaaaaaaaaaaaaaa bb cc\na: 1\n", "# aaaaaaaaaaaaaaaaaaaaaaaaaaa\n# bb cc\na: 1\n")]
    [InlineData("---\n# aaa bbb ccc ddd eee fff ggg hhh\n---\nb: 1\n", "---\n# aaa bbb ccc ddd\n# eee fff ggg hhh\n---\nb: 1\n")]
    [InlineData("# aaa bbb ccc ddd eee fff ggg hhh\n#\n# iii jjj\n", "# aaa bbb ccc ddd\n# eee fff ggg hhh\n#\n# iii jjj\n")]
    public void LineLengthRule_Fix_OwnLineComment_IsWrapped(string text, string expected)
    {
        // Arrange: a comment that is longer than the limit of 20

        // Act: fix with only this rule enabled
        var fixedText = FixedLines(text, 20);

        // Assert: the comment is wrapped within the limit
        Assert.Equal(expected, fixedText);
    }

    /// <summary>
    ///     Validates that comments that must not be re-wrapped stay as they are and remain as problems that are not
    ///     fixable: directives, shebangs, a comment without a space after the number sign, and a list item that is
    ///     one long word.
    /// </summary>
    [Theory]
    [InlineData("# yamllint disable rule:comments rule:colons rule:commas\na: 1\n")]
    [InlineData("#!/usr/bin/env some long interpreter line here\na: 1\n")]
    [InlineData("#no space after the number sign and a long text\na: 1\n")]
    public void LineLengthRule_Fix_CommentThatIsNotProse_StaysAndRemainsAsUnfixableProblem(string text)
    {
        // Arrange: a long comment that must not be re-wrapped

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(text, "line-length", Max(20));

        // Assert: unchanged, and the problem is reported as not fixable
        Assert.Equal(text, fixedFile.FixedText);
        var problem = Assert.Single(fixedFile.RemainingProblems);
        Assert.Equal("line-length", problem.RuleId);
        Assert.False(problem.Fixable);
    }

    /// <summary>
    ///     Validates that folded scalars are wrapped at single spaces with their indentation.
    /// </summary>
    [Theory]
    [InlineData("a: >\n  aaa bbb ccc ddd eee fff ggg hhh\n", "a: >\n  aaa bbb ccc ddd\n  eee fff ggg hhh\n")]
    [InlineData("a: >\n  aaa bbb ccc ddd eee fff ggg hhh\n\n  more\n", "a: >\n  aaa bbb ccc ddd\n  eee fff ggg hhh\n\n  more\n")]
    [InlineData("a: >-\n  aaa bbb ccc ddd eee fff ggg hhh iii\n", "a: >-\n  aaa bbb ccc ddd\n  eee fff ggg hhh\n  iii\n")]
    [InlineData("a: >+\n  aaa bbb ccc ddd eee fff ggg hhh iii\n\n\nb: 1\n", "a: >+\n  aaa bbb ccc ddd\n  eee fff ggg hhh\n  iii\n\n\nb: 1\n")]
    [InlineData("- >\n  aaa bbb ccc ddd eee fff ggg hhh\n", "- >\n  aaa bbb ccc ddd\n  eee fff ggg hhh\n")]
    [InlineData("a: >\r\n  aaa bbb ccc ddd eee fff ggg hhh\r\n", "a: >\r\n  aaa bbb ccc ddd\r\n  eee fff ggg hhh\r\n")]
    public void LineLengthRule_Fix_FoldedScalar_IsWrappedAtSpaces(string text, string expected)
    {
        // Arrange: a folded scalar whose content line is longer than the limit of 20

        // Act: fix with only this rule enabled
        var wrappedFolded = FixedLines(text, 20);

        // Assert: the content is wrapped, the value is the same (the shared checks verify that)
        Assert.Equal(expected, wrappedFolded);
    }

    /// <summary>
    ///     Validates that a line of a folded scalar that is indented further than the content, or starts with a tab,
    ///     is left as it is with the reason that it keeps its line breaks.
    /// </summary>
    [Theory]
    [InlineData("a: >\n  first\n    aaa bbb ccc ddd eee fff ggg hhh iii\n  last\n")]
    [InlineData("a: >\n  first\n  \taaa bbb ccc ddd eee fff ggg hhh iii\n  last\n")]
    public void LineLengthRule_Fix_MoreIndentedFoldedLine_IsReportedWithTheMoreIndentedReason(string text)
    {
        // Arrange: a folded scalar with a long line that is indented further than the others, or starts with a tab

        // Act: fix with only this rule enabled
        var reasons = ReportedReasons(text, 20);

        // Assert: unchanged, with the more-indented reason
        Assert.Equal([LineWrapPlanner.ReasonMoreIndented], reasons);
    }

    /// <summary>
    ///     Validates that the paragraph of a folded scalar that holds a long line is re-flowed as a whole, so that no
    ///     short line is left behind, and that the blank line, the next paragraph, and the header stay.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_FoldedScalar_ReflowsTheRunOfTheLongLine()
    {
        // Arrange: the folded value of the experiment, whose first line is too long for 120 columns
        var text = Yaml.Lines(
            "---",
            "note: >",
            "  This folded value is already in the folded style but its first line is much longer than the limit of one "
                + "hundred and twenty columns.",
            "  The second line is short.",
            string.Empty,
            "  A paragraph after a blank line.");

        // Act: fix with a limit of 120
        var reflowed = FixedLines(text, 120);

        // Assert: the first paragraph is re-flowed, the second is as it was
        Assert.Equal(
            Yaml.Lines(
                "---",
                "note: >",
                "  This folded value is already in the folded style but its first line is much longer than the limit of one "
                    + "hundred and",
                "  twenty columns. The second line is short.",
                string.Empty,
                "  A paragraph after a blank line."),
            reflowed);
    }

    /// <summary>
    ///     Validates the re-flow of a folded paragraph next to the forms that are not part of it: a more-indented
    ///     line, a line that starts with a tab, a run of spaces, keep chomping with its blank lines, and two long lines
    ///     in one paragraph.
    /// </summary>
    [Theory]
    [InlineData(
        "a: >\n  aaa bbb ccc ddd eee fff ggg hhh\n  iii\n    indented one two\n  mmm nnn\n",
        "a: >\n  aaa bbb ccc ddd\n  eee fff ggg hhh\n  iii\n    indented one two\n  mmm nnn\n")]
    [InlineData("a: >\n  aaa bbb ccc ddd eee fff\n  \tx\n", "a: >\n  aaa bbb ccc ddd\n  eee fff\n  \tx\n")]
    [InlineData("a: >\n  aaa  bbb ccc ddd eee fff ggg hhh\n", "a: >\n  aaa  bbb ccc ddd\n  eee fff ggg hhh\n")]
    [InlineData("a: >+\n  aaa bbb ccc ddd eee fff ggg\n\n\nb: 1\n", "a: >+\n  aaa bbb ccc ddd\n  eee fff ggg\n\n\nb: 1\n")]
    [InlineData(
        "a: >\n  aaa bbb ccc ddd eee fff ggg\n  hhh iii jjj kkk lll mmm nnn\n",
        "a: >\n  aaa bbb ccc ddd\n  eee fff ggg hhh\n  iii jjj kkk lll\n  mmm nnn\n")]
    [InlineData("- >-\n  aaa bbb\n  ccc ddd eee fff ggg hhh\n", "- >-\n  aaa bbb ccc ddd\n  eee fff ggg hhh\n")]
    public void LineLengthRule_Fix_FoldedRun_IsReflowedAndTheRestStays(string text, string expected)
    {
        // Arrange: a folded scalar with a long line, with a limit of 20

        // Act: fix with only this rule enabled (the shared checks verify the value and the stability)
        var reflowed = FixedLines(text, 20);

        // Assert: only the paragraph of the long line changed
        Assert.Equal(expected, reflowed);
    }

    /// <summary>
    ///     Validates that a folded paragraph with white space at the end of a line, or under an explicit indentation
    ///     indicator, is left as it is with its reason, because loaders read such text differently.
    /// </summary>
    [Theory]
    [InlineData("a: >\n  aaa bbb ccc ddd eee fff ggg hhh \n")]
    [InlineData("a: >\n  aaa bbb ccc ddd eee fff ggg hhh\n  iii\t\n")]
    [InlineData("a: >2\n    lead\n  aaa bbb ccc ddd eee fff ggg\n")]
    public void LineLengthRule_Fix_FoldedParagraphThatIsNotExact_IsReported(string text)
    {
        // Arrange: a folded scalar with trailing white space or an indentation indicator, with a limit of 20

        // Act: fix with only this rule enabled
        var reasons = ReportedReasons(text, 20);

        // Assert: unchanged, with the reason of the paragraph
        Assert.Equal([LineWrapPlanner.ReasonFoldedParagraph], reasons);
    }

    /// <summary>
    ///     Validates that a long single-word plain scalar that is text for YAML 1.1 but a number for YAML 1.2 is not
    ///     rewritten as a double-quoted scalar: that would change the value under YAML 1.2.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_LongWordThatIsANumberUnderYaml12_IsNotQuoted()
    {
        // Arrange: a number-like word without a dot, which is text under YAML 1.1 and a float under YAML 1.2
        const string text = "a: 1e999999999999999999999999\n";

        // Act: fix with only this rule enabled; the helper asserts that both schemas load the same data
        var fixedFile = FixSupport.FixOnly(text, "line-length", Max(20));

        // Assert: the word moves to the next line but is not quoted, and the line, which is one word, is no problem
        Assert.Equal("a:\n  1e999999999999999999999999\n", fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates the long line of issue 21: a line in the content of a literal block scalar is never rewritten,
    ///     and is reported at its position with the reason that tells the user what to do.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_LiteralScalar_IsReportedWithTheLiteralReason()
    {
        // Arrange: the justification of a requirement whose second content line is longer than 120 columns
        var text = Yaml.Lines(
            "---",
            "justification: |",
            "  YAML, Markdown, and spelling quality enforcement depends on the linting and",
            "  fixing capabilities of YamlLint, LintMark, and TextLint. This grouping requirement links those OTS "
                + "requirements to the root",
            "  so they participate in orphan detection.");

        // Act: fix with a limit of 120
        var fixedFile = FixSupport.FixOnly(text, "line-length", Max(120));

        // Assert: unchanged, one problem at 4:121, with the literal reason
        var refused = Assert.Single(fixedFile.RefusedFixes);
        Assert.Equal(text, fixedFile.FixedText);
        Assert.Equal(("line-length", 4, 121), (refused.RuleId, refused.Line, refused.Column));
        Assert.Equal(
            "cannot shorten without changing how the value is written; reflow by hand, or use `>` if the line breaks don't matter",
            refused.Reason);
    }

    /// <summary>
    ///     Validates that the content of a literal block scalar stays as it is in every form: chomping, an indentation
    ///     indicator, a sequence entry, a nested mapping, carriage return line feeds, several long lines, trailing blank
    ///     lines, and a comment in the header.
    /// </summary>
    [Theory]
    [InlineData("a: |\n  aaa bbb ccc ddd eee fff ggg hhh iii\n", 1)]
    [InlineData("a: |-\n  aaa bbb ccc ddd eee fff ggg hhh iii\nb: 1\n", 1)]
    [InlineData("a: |2\n   aaa bbb ccc ddd eee fff ggg hhh iii\n", 1)]
    [InlineData("- |\n  aaa bbb ccc ddd eee fff ggg hhh iii\n- b\n", 1)]
    [InlineData("- key: |\n    aaa bbb ccc ddd eee fff ggg hhh iii\n  other: 1\n", 1)]
    [InlineData("a: |\r\n  aaa bbb ccc ddd eee fff ggg hhh iii\r\nb: 1\r\n", 1)]
    [InlineData("a: |\n  aaa bbb ccc ddd eee fff ggg hhh iii\n  jjj kkk lll mmm nnn ooo ppp qqq rrr\n", 2)]
    [InlineData("a long key name: |\n  aaa bbb ccc ddd eee fff\n", 1)]
    [InlineData("a: |+\n  aaa bbb ccc ddd eee fff ggg hhh iii\n\n\nb: 1\n", 1)]
    [InlineData("a: | # note\n  aaa bbb ccc ddd eee fff ggg hhh iii\n", 1)]
    public void LineLengthRule_Fix_LiteralScalarForms_AreLeftUnchanged(string text, int count)
    {
        // Arrange: a literal scalar whose content is longer than the limit of 20

        // Act: fix with only this rule enabled
        var reasons = ReportedReasons(text, 20);

        // Assert: unchanged, each long line with the literal reason
        Assert.Equal(Enumerable.Repeat(LineWrapPlanner.ReasonLiteral, count), reasons);
    }

    /// <summary>
    ///     Validates that a script in a literal block scalar, as in a workflow, is never broken, and that each long
    ///     line of it is reported.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_LiteralScript_IsReportedAndUnchanged()
    {
        // Arrange: a workflow step whose script has three lines that are longer than 120 columns
        var text = Yaml.Lines(
            "---",
            "jobs:",
            "  build:",
            "    steps:",
            "      - name: Download and check",
            "        run: |",
            "          set -e",
            "          for file in alpha beta gamma; do",
            "            curl --fail --silent --show-error --location --retry 3 --output \"$file.tar.gz\" "
                + "\"https://example.com/downloads/releases/v1.2.3/packages/$file/$file-linux-x64.tar.gz\"",
            "          done",
            "          if [ -n \"${GITHUB_TOKEN:-}\" ]; then",
            "            echo \"Authenticated download with a token for the repository ${GITHUB_REPOSITORY} at commit "
                + "${GITHUB_SHA} in run ${GITHUB_RUN_ID}\"",
            "          fi",
            "          dotnet test --configuration Release --no-build --logger \"trx;LogFileName=results.trx\" "
                + "--results-directory artifacts/test-results --collect \"XPlat Code Coverage\"");

        // Act: fix with a limit of 120
        var reasons = ReportedReasons(text, 120);

        // Assert: unchanged, three lines with the literal reason
        Assert.Equal(Enumerable.Repeat(LineWrapPlanner.ReasonLiteral, 3), reasons);
    }

    /// <summary>
    ///     Validates that a key that is too long is never rewritten, in a block mapping, before a block scalar, with
    ///     carriage return line feeds, behind a sequence entry, as an explicit key (also with an anchor and a tag, and
    ///     as a folded or literal block scalar), and in a flow mapping, and is reported with the key reason.
    /// </summary>
    [Theory]
    [InlineData("the key of this mapping is rather long: 1\n")]
    [InlineData("a:\n  the key of this mapping: |\n    text\n")]
    [InlineData("the key of this mapping: aaa bbb ccc\r\n")]
    [InlineData("- averyveryverylongkeyname: 1\n")]
    [InlineData("{averyveryverylongkeyname: 1}\n")]
    [InlineData("averyveryverylongkeynamethatiswaytoolongforline: 1\n")]
    [InlineData("? aaa bbb ccc ddd eee fff ggg\n: 1\n")]
    [InlineData("- ? aaa bbb ccc ddd eee fff ggg\n  : x\n")]
    [InlineData("? &a !!str aaa bbb ccc ddd eee\n: 1\n")]
    [InlineData("{? aaa bbb ccc ddd eee}\n")]
    [InlineData("{? aaa bbb ccc ddd e}\n")]
    [InlineData("? >\n  aaa bbb ccc ddd eee fff ggg\n: 1\n")]
    [InlineData("? |\n  aaa bbb ccc ddd eee fff ggg\n: 1\n")]
    public void LineLengthRule_Fix_LongKey_IsReportedWithTheKeyReason(string text)
    {
        // Arrange: a key that is longer than the limit of 20

        // Act: fix with only this rule enabled
        var reasons = ReportedReasons(text, 20);

        // Assert: unchanged, with the key reason
        Assert.Equal([LineWrapPlanner.ReasonKey], reasons);
    }

    /// <summary>
    ///     Validates that the header of a block scalar that does not fit behind its key moves to a line of its own,
    ///     below the key, so that the content of the scalar is the same.
    /// </summary>
    [Theory]
    [InlineData("a-key-of-19-chars-x: |\n  text\n", "a-key-of-19-chars-x:\n  |\n  text\n")]
    [InlineData("a-key-of-19-chars-x: |\r\n  text\r\n", "a-key-of-19-chars-x:\r\n  |\r\n  text\r\n")]
    [InlineData("a:\n  a-key-of-16-chars: >-\n    text\n", "a:\n  a-key-of-16-chars:\n    >-\n    text\n")]
    public void LineLengthRule_Fix_BlockScalarHeaderBehindLongKey_MovesToItsOwnLine(string text, string expected)
    {
        // Arrange: a key that fits, followed by the header of a block scalar that reaches beyond the limit of 20

        // Act: fix with only this rule enabled (the shared checks verify that the value is the same)
        var movedHeader = FixedLines(text, 20);

        // Assert: the header is on the line below the key
        Assert.Equal(expected, movedHeader);
    }

    /// <summary>
    ///     Validates that a scalar in a flow collection that ends within the limit, and is followed by the closing
    ///     bracket beyond it, is wrapped.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_ScalarBeforeTheClosingBracketBeyondTheLimit_IsWrapped()
    {
        // Arrange: a flow sequence whose quoted scalar ends at the limit of 20, so that only the bracket is beyond it
        const string text = "- ['aaa bbb ccc ddd']\n";

        // Act: fix with only this rule enabled (the shared checks verify that the value is the same)
        var wrappedScalar = FixedLines(text, 20);

        // Assert: the quoted scalar is broken at a space
        Assert.Equal("- ['aaa bbb ccc\n    ddd']\n", wrappedScalar);
    }


    /// <summary>
    ///     Validates that a list item in a comment that is one long word, such as a URL, keeps its marker on its line
    ///     and puts the word on a line of its own, which the rule accepts.
    /// </summary>
    [Theory]
    [InlineData("# - https://example.com/aaaaaaaaaaaaaaaaaaaaaaaa\na: 1\n", "# -\n# https://example.com/aaaaaaaaaaaaaaaaaaaaaaaa\na: 1\n")]
    [InlineData("  #   - https://example.com/aaaaaaaaaaaaaaaaaaaaaaaa\na: 1\n", "  #   -\n  # https://example.com/aaaaaaaaaaaaaaaaaaaaaaaa\na: 1\n")]
    [InlineData("# - https://example.com/aaaaaaaaaaaaaaaaaaaaaaaa\r\na: 1\r\n", "# -\r\n# https://example.com/aaaaaaaaaaaaaaaaaaaaaaaa\r\na: 1\r\n")]
    public void LineLengthRule_Fix_CommentListItemThatIsOneLongWord_PutsTheWordOnItsOwnLine(string text, string expected)
    {
        // Arrange: a commented list item that is one URL, which the rule does not accept behind a marker

        // Act: fix with only this rule enabled
        var split = FixedLines(text, 20);

        // Assert: the marker and the word are on separate lines, with the line ends of the file
        Assert.Equal(expected, split);
    }

    /// <summary>
    ///     Validates that a comment behind the header of a block scalar that makes the header too long stays on its
    ///     line, and the line is reported with the comment reason.
    /// </summary>
    [Theory]
    [InlineData("key: |   # a note that makes the line long\n  aaa\n", 20)]
    [InlineData("a: > # a comment that makes this header too long\n  x\n", 30)]
    public void LineLengthRule_Fix_HeaderComment_StaysAndIsReported(string text, int max)
    {
        // Arrange: a block scalar whose header is too long because of its comment

        // Act: fix with only this rule enabled
        var reasons = ReportedReasons(text, max);

        // Assert: unchanged, with the reason for a comment that alone makes the line too long
        Assert.Equal([LineWrapPlanner.ReasonCommentOnly], reasons);
    }

    /// <summary>
    ///     Validates that a comment behind the last line of a scalar that spans lines stays on its line, and the line
    ///     is reported.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_CommentBehindMultiLineScalar_StaysAndIsReported()
    {
        // Arrange: a quoted scalar over two lines whose last line is too long because of a comment
        const string text = "key: \"aaa bbb\n  ccc\"  # a note\n";

        // Act: fix with a limit of 14
        var reasons = ReportedReasons(text, 14);

        // Assert: unchanged, with the reason for a comment that alone makes the line too long
        Assert.Equal([LineWrapPlanner.ReasonCommentOnly], reasons);
    }
    /// <summary>
    ///     Validates that plain scalars are broken at single spaces, and that the continuation lines are indented
    ///     two spaces behind the content of the line that the scalar starts on.
    /// </summary>
    [Theory]
    [InlineData("key: aaa bbb ccc ddd eee fff ggg hhh iii jjj\n", "key: aaa bbb ccc ddd\n  eee fff ggg hhh\n  iii jjj\n")]
    [InlineData("- aaa bbb ccc ddd eee fff ggg hhh iii jjj\n", "- aaa bbb ccc ddd\n  eee fff ggg hhh\n  iii jjj\n")]
    [InlineData("- key: aaa bbb ccc ddd eee fff ggg hhh iii jjj\n", "- key: aaa bbb ccc\n    ddd eee fff ggg\n    hhh iii jjj\n")]
    [InlineData("- - aaa bbb ccc ddd eee fff ggg hhh iii jjj\n", "- - aaa bbb ccc ddd\n    eee fff ggg hhh\n    iii jjj\n")]
    [InlineData("aaa bbb ccc ddd eee fff ggg hhh iii jjj\n", "aaa bbb ccc ddd eee\nfff ggg hhh iii jjj\n")]
    [InlineData("a:\n  b:\n    key: aaa bbb ccc ddd eee fff ggg hhh iii jjj\n", "a:\n  b:\n    key: aaa bbb ccc\n      ddd eee fff\n      ggg hhh iii\n      jjj\n")]
    [InlineData("- key: aaa\n  other: bbb ccc ddd eee fff ggg hhh iii jjj kkk\n", "- key: aaa\n  other: bbb ccc ddd\n    eee fff ggg hhh\n    iii jjj kkk\n")]
    [InlineData("- ? x\n  : aaa bbb ccc ddd eee fff ggg hhh iii jjj kkk\n", "- ? x\n  : aaa bbb ccc ddd\n    eee fff ggg hhh\n    iii jjj kkk\n")]
    [InlineData("key: aaa bbb ccc ddd eee fff\r\nb: 2\r\n", "key: aaa bbb ccc ddd\r\n  eee fff\r\nb: 2\r\n")]
    public void LineLengthRule_Fix_PlainScalar_IsBrokenWithTheIndentOfItsContext(string text, string expected)
    {
        // Arrange: a plain scalar longer than the limit of 20 in different contexts

        // Act: fix with only this rule enabled
        var brokenPlain = FixedLines(text, 20);

        // Assert: the scalar is broken at spaces and the continuation lines are indented
        Assert.Equal(expected, brokenPlain);
    }

    /// <summary>
    ///     Validates that the lines of a scalar that already continues over several lines keep their indentation
    ///     and that only the lines that are too long are broken.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_MultiLinePlainScalar_KeepsTheIndentOfItsContinuationLines()
    {
        // Arrange: a plain scalar of three lines of which the second one is too long
        const string text = "key: aaa bbb\n  ccc ddd eee fff ggg hhh iii jjj kkk lll mmm\n  nnn\n";

        // Act: fix with only this rule enabled
        var fixedText = FixedLines(text, 20);

        // Assert: the long line is broken with the indentation of the lines around it
        Assert.Equal("key: aaa bbb\n  ccc ddd eee fff\n  ggg hhh iii jjj\n  kkk lll mmm\n  nnn\n", fixedText);
    }

    /// <summary>
    ///     Validates that a plain scalar whose first word does not fit behind its key moves to the next line, and
    ///     that the tag and the anchor travel with it.
    /// </summary>
    [Theory]
    [InlineData("key: aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\n", "key:\n  aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\n")]
    [InlineData("key: 123456789012345678901234567890\n", "key:\n  123456789012345678901234567890\n")]
    [InlineData("key: https://example.com/aaaaaaaaaaaaaaaaaaaaaaaaaa\n", "key:\n  https://example.com/aaaaaaaaaaaaaaaaaaaaaaaaaa\n")]
    [InlineData("key: aaa bbb https://example.com/aaaaaaaaaaaaaaaaaaaaaaaaaa ccc\n", "key: aaa bbb\n  https://example.com/aaaaaaaaaaaaaaaaaaaaaaaaaa\n  ccc\n")]
    [InlineData("- aaa bbb https://example.com/aaaaaaaaaaaaaaaaaaaaaaaaaa\n", "- aaa bbb\n  https://example.com/aaaaaaaaaaaaaaaaaaaaaaaaaa\n")]
    [InlineData("key: \"aaaaaaaaaaaaaaaaaaaaaaaaa\"\n", "key:\n  \"aaaaaaaaaaaaaaaaaaaaaaaaa\"\n")]
    [InlineData("key: aaa\r\n# x\r\n", "key:\r\n  aaa\r\n# x\r\n")]
    public void LineLengthRule_Fix_ValueThatDoesNotFitBehindItsKey_MovesToTheNextLine(string text, string expected)
    {
        // Arrange: a value with a word that is longer than what fits behind its key, with a limit of 20 (5 for
        // the last case)
        var max = text.Contains("# x", StringComparison.Ordinal) ? 5 : 20;

        // Act: fix with only this rule enabled
        var fixedText = FixedLines(text, max);

        // Assert: the value is on its own line, indented behind the key
        Assert.Equal(expected, fixedText);
    }

    /// <summary>
    ///     Validates that a tag and an anchor stay in front of the first word, and that they move with the value.
    /// </summary>
    [Theory]
    [InlineData("key: !!str aaa bbb ccc ddd eee fff ggg hhh\n", "key: !!str aaa bbb\n  ccc ddd eee fff\n  ggg hhh\n")]
    [InlineData("key: &anc aaa bbb ccc ddd eee fff ggg hhh\n", "key: &anc aaa bbb\n  ccc ddd eee fff\n  ggg hhh\n")]


    public void LineLengthRule_Fix_TagAndAnchor_TravelWithTheValue(string text, string expected)
    {
        // Arrange: a value with a tag, an anchor, or both

        // Act: fix with only this rule enabled
        var withTag = FixedLines(text, 20);

        // Assert: the tag and the anchor are in front of the value
        Assert.Equal(expected, withTag);
    }

    /// <summary>
    ///     Validates that a value without a single space at which every line fits is never rewritten, and is reported
    ///     with the break reason: every space doubled, every space escaped, a word with a tag or an anchor that does not
    ///     fit behind its key, and a tagged word followed by another word.
    /// </summary>
    [Theory]
    [InlineData("key: aaa  bbb  ccc  ddd  eee  fff  ggg  hhh\n")]
    [InlineData("key: \"aaa\\ bbb\\ ccc\\ ddd\\ eee\\ fff\\ ggg\\ hhh\"\n")]
    [InlineData("key: !!str aaaaaaaaaaaaaaaaaaaaaaaaa\n")]
    [InlineData("key: &anc aaaaaaaaaaaaaaaaaaaaaaaaa\n")]
    [InlineData("key: &anc !!str aaaaaaaaaaaaaaaaaaaaaaaaa bbb\n")]
    public void LineLengthRule_Fix_NoSingleSpaceToBreakAt_IsReportedWithTheBreakReason(string text)
    {
        // Arrange: a value that has no single space where a break makes every line fit within 20

        // Act: fix with only this rule enabled
        var reasons = ReportedReasons(text, 20);

        // Assert: unchanged, with the break reason
        Assert.Equal([LineWrapPlanner.ReasonCannotBreak], reasons);
    }

    /// <summary>
    ///     Validates the experiment case of forty words joined by two spaces each, plain and double-quoted: no break
    ///     keeps the value, so the line is reported.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LineLengthRule_Fix_OnlyDoubleSpaces_IsReportedWithTheBreakReason(bool quoted)
    {
        // Arrange: forty words joined by two spaces, as a plain or a double-quoted value
        var words = string.Join("  ", Enumerable.Repeat("word", 40));
        var text = Yaml.Lines("---", "root:", "  value: " + (quoted ? "\"" + words + "\"" : words), "  next: 1");

        // Act: fix with a limit of 120
        var reasons = ReportedReasons(text, 120);

        // Assert: unchanged, with the break reason
        Assert.Equal([LineWrapPlanner.ReasonCannotBreak], reasons);
    }

    /// <summary>
    ///     Validates that runs of spaces and a tab in a value are never places to break, and that the value is broken
    ///     at a single space instead, in its style.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_RunsOfSpacesAndTab_AreNeverBreakPoints()
    {
        // Arrange: the double-quoted and plain values of the experiment, with double spaces and a tab
        var text = Yaml.Lines(
            "---",
            "aligned: \"Column one  has two spaces  between some words, and a\ttab here, so the line cannot be broken at "
                + "those places in the value.\"",
            "plain: Column one  has two spaces  between some words and the rest is long enough to go past the limit of one "
                + "hundred twenty.");

        // Act: fix with a limit of 120
        var fixedText = FixedLines(text, 120);

        // Assert: broken at a single space near the limit, with the double spaces and the tab kept
        Assert.Equal(
            Yaml.Lines(
                "---",
                "aligned: \"Column one  has two spaces  between some words, and a\ttab here, so the line cannot be broken at "
                    + "those places",
                "  in the value.\"",
                "plain: Column one  has two spaces  between some words and the rest is long enough to go past the limit of one "
                    + "hundred",
                "  twenty."),
            fixedText);
    }

    /// <summary>
    ///     Validates that a double-quoted value with escaped line feeds on one line is wrapped in place by default, with
    ///     its style and its escapes kept.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_DoubleQuotedWithEscapedLineFeeds_IsWrappedInPlaceByDefault()
    {
        // Arrange: the message of the experiment, a double-quoted value with escaped line feeds
        var text = Yaml.Lines(
            "---",
            "message: \"First line of a message that is long enough to need a fix when it is written out on one line.\\n"
                + "Second line of the message, which is also quite long.\\n\\nThird paragraph.\\n\"");

        // Act: fix with a limit of 120 and without unsafe fixes
        var fixedText = FixedLines(text, 120);

        // Assert: the value is broken at a single space and stays double-quoted
        Assert.Equal(
            Yaml.Lines(
                "---",
                "message: \"First line of a message that is long enough to need a fix when it is written out on one line.\\n"
                    + "Second line of",
                "  the message, which is also quite long.\\n\\nThird paragraph.\\n\""),
            fixedText);
    }

    /// <summary>
    ///     Validates that the continuation lines of a sequence entry and of a mapping entry in a sequence are indented
    ///     two spaces deeper than the entry and the key.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_SequenceAndNestedEntries_ContinueTwoSpacesDeeper()
    {
        // Arrange: a sequence entry and a mapping entry in a sequence, both too long for 30
        var text = Yaml.Lines("list:", "  - aaa bbb ccc ddd eee fff ggg hhh iii", "  - key: aaa bbb ccc ddd eee fff ggg hhh");

        // Act: fix with a limit of 30
        var fixedText = FixedLines(text, 30);

        // Assert: the entry continues at column 4 and the value of the key at column 6
        Assert.Equal(
            Yaml.Lines("list:", "  - aaa bbb ccc ddd eee fff", "    ggg hhh iii", "  - key: aaa bbb ccc ddd eee", "      fff ggg hhh"),
            fixedText);
    }

    /// <summary>
    ///     Validates that single-quoted and double-quoted scalars are broken at single spaces and keep their quotes
    ///     and escapes.
    /// </summary>
    [Theory]
    [InlineData("key: 'aaa bbb ccc ddd eee fff ggg hhh iii jjj'\n", "key: 'aaa bbb ccc\n  ddd eee fff ggg\n  hhh iii jjj'\n")]
    [InlineData("key: \"aaa bbb ccc ddd eee fff ggg hhh iii jjj\"\n", "key: \"aaa bbb ccc\n  ddd eee fff ggg\n  hhh iii jjj\"\n")]
    [InlineData("key: 'it''s aaa bbb ccc ddd eee fff ggg hhh iii jjj'\n", "key: 'it''s aaa bbb\n  ccc ddd eee fff\n  ggg hhh iii jjj'\n")]
    [InlineData("key: \"aaa \\\"bbb\\\" ccc ddd eee fff ggg hhh iii\"\n", "key: \"aaa \\\"bbb\\\"\n  ccc ddd eee fff\n  ggg hhh iii\"\n")]
    [InlineData("key: \"aaa\\nbbb ccc ddd eee fff ggg hhh iii\"\n", "key: \"aaa\\nbbb ccc\n  ddd eee fff ggg\n  hhh iii\"\n")]
    [InlineData("- 'aaa bbb ccc ddd eee fff ggg hhh'\n", "- 'aaa bbb ccc ddd\n  eee fff ggg hhh'\n")]
    [InlineData("key: 'x\n  aaa bbb ccc ddd eee fff ggg hhh iii jjj kkk'\n", "key: 'x\n  aaa bbb ccc ddd\n  eee fff ggg hhh\n  iii jjj kkk'\n")]
    public void LineLengthRule_Fix_QuotedScalar_IsBrokenAtSingleSpaces(string text, string expected)
    {
        // Arrange: a quoted scalar longer than the limit of 20

        // Act: fix with only this rule enabled
        var brokenQuoted = FixedLines(text, 20);

        // Assert: the scalar is broken, with the quotes and escapes as they were
        Assert.Equal(expected, brokenQuoted);
    }

    /// <summary>
    ///     Validates that plain scalars that read as other types are broken like others when they have several
    ///     words, because they are strings then.
    /// </summary>
    [Theory]
    [InlineData("key: yes yes yes yes yes yes yes yes yes\n", "key: yes yes yes yes\n  yes yes yes yes\n  yes\n")]
    [InlineData("key: ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~ ~\n", "key: ~ ~ ~ ~ ~ ~ ~ ~\n  ~ ~ ~ ~ ~ ~ ~ ~\n")]
    [InlineData("key: 1.5 2.5 3.5 4.5 5.5 6.5 7.5 8.5 9.5\n", "key: 1.5 2.5 3.5 4.5\n  5.5 6.5 7.5 8.5\n  9.5\n")]
    public void LineLengthRule_Fix_MultiWordScalarThatLooksLikeAnotherType_IsBrokenAtSpaces(string text, string expected)
    {
        // Arrange: a plain scalar of several words that are each a boolean, null, or number

        // Act: fix with only this rule enabled
        var brokenWords = FixedLines(text, 20);

        // Assert: broken at spaces
        Assert.Equal(expected, brokenWords);
    }

    /// <summary>
    ///     Validates that a plain scalar that is a number and does not fit, when long words are not allowed, is left
    ///     as it is: no break makes every line fit, and the number is never rewritten as a string.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_NumberThatDoesNotFitAndNoWordsAllowed_IsLeftUnchanged()
    {
        // Arrange: a number that is longer than the limit
        const string text = "key: 123456789012345678901234567890\n";

        // Act: fix with long words not allowed
        var reasons = ReportedReasons(text, 20, Flag("allow-non-breakable-words", false));

        // Assert: unchanged, with the break reason
        Assert.Equal([LineWrapPlanner.ReasonCannotBreak], reasons);
    }

    /// <summary>
    ///     Validates that flow collections are broken after commas, and that the continuation lines keep the
    ///     indentation of the lines of a collection that is already continued.
    /// </summary>
    [Theory]
    [InlineData("key: [aaa, bbb, ccc, ddd, eee, fff, ggg]\n", "key: [aaa, bbb, ccc,\n  ddd, eee, fff,\n  ggg]\n")]
    [InlineData("key: [aaa, [bbb, ccc], ddd, eee, fff, ggg]\n", "key: [aaa, [bbb,\n  ccc], ddd, eee,\n  fff, ggg]\n")]
    [InlineData("key: {aaa: 1, bbb: 2, ccc: 3, ddd: 4, eee: 5}\n", "key: {aaa: 1,\n  bbb: 2, ccc: 3,\n  ddd: 4, eee: 5}\n")]
    [InlineData("key: [aaa, bbb, ccc,\n  ddd, eee, fff, ggg, hhh, iii]\n", "key: [aaa, bbb, ccc,\n  ddd, eee, fff,\n  ggg, hhh, iii]\n")]
    [InlineData("key: [aaa,\n    bbb, ccc, ddd, eee, fff, ggg]\n", "key: [aaa,\n    bbb, ccc, ddd,\n    eee, fff, ggg]\n")]
    [InlineData("- [aaa, bbb, ccc, ddd, eee, fff, ggg]\n", "- [aaa, bbb, ccc,\n    ddd, eee, fff,\n    ggg]\n")]
    [InlineData("- {aaa: 1, bbb: 2, ccc: 3, ddd: 4}\n", "- {aaa: 1, bbb: 2,\n    ccc: 3, ddd: 4}\n")]
    [InlineData("key: [aaa, bbb, ccc, ddd, eee, fff, ggg]\r\n", "key: [aaa, bbb, ccc,\r\n  ddd, eee, fff,\r\n  ggg]\r\n")]
    [InlineData("key: ['a,b', 'c,d', 'e,f', 'g,h', 'i,j']\n", "key: ['a,b', 'c,d',\n  'e,f', 'g,h',\n  'i,j']\n")]
    [InlineData("key: {a: 1, b: 2, c: [ddd, eee, fff], g: 4}\n", "key: {a: 1, b: 2,\n  c: [ddd, eee,\n  fff], g: 4}\n")]
    public void LineLengthRule_Fix_FlowCollection_IsBrokenAfterCommas(string text, string expected)
    {
        // Arrange: a flow sequence or mapping longer than the limit of 20

        // Act: fix with only this rule enabled
        var brokenFlow = FixedLines(text, 20);

        // Assert: broken after commas
        Assert.Equal(expected, brokenFlow);
    }

    /// <summary>
    ///     Validates that a flow collection that has a single long entry and no comma is never rewritten, and is
    ///     reported with the flow reason.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_FlowCollectionWithOneLongEntry_IsReportedWithTheFlowReason()
    {
        // Arrange: a flow sequence of one word that is longer than the limit
        const string text = "key: [aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa]\n";

        // Act: fix with only this rule enabled
        var reasons = ReportedReasons(text, 20);

        // Assert: unchanged, with the flow reason
        Assert.Equal([LineWrapPlanner.ReasonFlow], reasons);
    }

    /// <summary>
    ///     Validates that a comment behind content is never moved off its line, whether the comment alone makes the
    ///     line too long or the content is too long as well: behind a plain value, behind a value in an indented
    ///     mapping, with carriage return line feeds, behind a long prose value, and behind a flow collection.
    /// </summary>
    [Theory]
    [InlineData("key: aaa # a long comment text here to exceed\n", 30, true)]
    [InlineData("  key: aaa # a long comment text here to exceed\n", 30, true)]
    [InlineData("key: aaa bbb # a\n", 12, true)]
    [InlineData("key: aaa # a long comment text here to exceed\r\n", 30, true)]
    [InlineData("key: aaa bbb ccc ddd eee fff # c\n", 20, false)]
    [InlineData("key: [aaa, bbb, ccc, ddd] # c\n", 20, false)]
    public void LineLengthRule_Fix_InlineComment_IsNeverMovedOffItsLine(string text, int max, bool commentOnly)
    {
        // Arrange: a line that is too long because of its inline comment, or because of its content

        // Act: fix with only this rule enabled
        var reasons = ReportedReasons(text, max);

        // Assert: unchanged, with the reason for the comment alone or for a line with a comment
        Assert.Equal([commentOnly ? LineWrapPlanner.ReasonCommentOnly : LineWrapPlanner.ReasonComment], reasons);
    }

    /// <summary>
    ///     Validates the line of issue 22: a SHA-pinned action whose version comment is behind it stays as it is, with
    ///     the comment on its line, and is reported, with the default limit and with a limit of 120.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_ShaPinnedUses_KeepsTheCommentAndIsReported()
    {
        // Arrange: the workflow step of the issue, and the steps of the experiment
        var issue = Yaml.Lines(
            "---",
            "jobs:",
            "  build:",
            "    steps:",
            "      - uses: actions/some-long-owner-name/some-long-action-name@0123456789abcdef0123456789abcdef01234567 # v4.1.1");
        var experiment = Yaml.Lines(
            "---",
            "steps:",
            "  - uses: actions/setup-dotnet@67a3573c9a986a3f9c594539f4ab511d57bb3ce9  # v4.3.1 pinned by SHA so that it "
                + "cannot change silently",
            "  - name: Upload",
            "    uses: actions/upload-artifact@ea165f8d65b6e75b540449e92b4886f43607fa02 # v4.6.2 with a long comment after it");

        // Act: fix the issue with the default limit of 80, and the experiment with a limit of 120
        var issueFile = FixSupport.FixOnly(issue, "line-length");
        var experimentReasons = ReportedReasons(experiment, 120);

        // Assert: both are unchanged; the action of the issue is too long itself, the step of the experiment only
        // because of its comment
        Assert.Equal(issue, issueFile.FixedText);
        Assert.Equal([LineWrapPlanner.ReasonComment], issueFile.RefusedFixes.Select(refused => refused.Reason));
        Assert.Equal([LineWrapPlanner.ReasonCommentOnly], experimentReasons);
    }

    /// <summary>
    ///     Validates that a long prose value with a comment behind it is not broken, and that a value that would fit
    ///     without its comment stays as well: the comment never moves and is never left behind another part of the
    ///     value.
    /// </summary>
    [Theory]
    [InlineData(
        "description: This plain scalar is a single long sentence of prose that does not fit within the limit of "
            + "one hundred and twenty characters # see the guide\n",
        false)]
    [InlineData(
        "description: This plain scalar is a sentence of prose that fits within the limit of one hundred and twenty "
            + "characters # but not with its comment\n",
        true)]
    public void LineLengthRule_Fix_ProseValueWithComment_IsLeftAndReported(string text, bool commentOnly)
    {
        // Arrange: a prose value with a comment behind it

        // Act: fix with a limit of 120
        var reasons = ReportedReasons(text, 120);

        // Assert: unchanged, with the reason for the comment alone or for a line with a comment
        Assert.Equal([commentOnly ? LineWrapPlanner.ReasonCommentOnly : LineWrapPlanner.ReasonComment], reasons);
    }

    /// <summary>
    ///     Validates that a directive comment behind content is not moved, so that it keeps its effect.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_DirectiveCommentBehindContent_IsNotMoved()
    {
        // Arrange: a long line whose comment disables the rule for the line
        const string text = "key: aaa # yamllint disable-line rule:line-length\n";

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(text, "line-length", Max(20));

        // Assert: unchanged, nothing remains because the directive applies, and no note is given
        Assert.Equal(text, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
        Assert.Empty(fixedFile.RefusedFixes);
    }

    /// <summary>
    ///     Validates that a directive comment for another rule behind content is treated like any comment behind
    ///     content: the line is not broken, the directive stays on its line, and the line is reported with the
    ///     reason of a comment, also for a range directive and for a directive behind the header of a block scalar.
    /// </summary>
    [Theory]
    [InlineData("key: aaa bbb ccc ddd eee  # yamllint disable-line rule:truthy\n", false)]
    [InlineData("key: aaa  # yamllint disable-line rule:truthy\n", true)]
    [InlineData("key: aaa bbb ccc ddd eee  # yamllint disable rule:truthy\n", false)]
    [InlineData("a-key-of-19-chars-x: |  # yamllint disable-line rule:truthy\n  text\n", false)]
    public void LineLengthRule_Fix_DirectiveForAnotherRuleBehindContent_IsLeftWithTheCommentReason(string text, bool commentOnly)
    {
        // Arrange: a long line with a directive for the truthy rule behind its content

        // Act: fix with a limit of 20
        var reasons = ReportedReasons(text, 20);

        // Assert: unchanged, with the reason for the comment alone or for a line with a comment
        Assert.Equal([commentOnly ? LineWrapPlanner.ReasonCommentOnly : LineWrapPlanner.ReasonComment], reasons);
    }

    /// <summary>
    ///     Validates that things that must not be broken stay as they are and remain as problems that are not
    ///     fixable: aliases and long tags.
    /// </summary>
    [Theory]
    [InlineData("key: *averyveryverylongaliasnamethatiswaytoolong\n")]
    [InlineData("key: !averyveryverylongtagnamethatiswaytoolong aaa\n")]
    public void LineLengthRule_Fix_UnbreakableItem_StaysAndRemainsAsUnfixableProblem(string text)
    {
        // Arrange: a line with an alias or a tag that is longer than the limit of 20

        // Act: fix with only this rule enabled
        var unbreakable = FixSupport.FixOnly(text, "line-length", Max(20));

        // Assert: unchanged, one problem that is not fixable, at the line of the item
        Assert.Equal(text, unbreakable.FixedText);
        var problem = Assert.Single(unbreakable.RemainingProblems);
        Assert.Equal(("line-length", 1), (problem.RuleId, problem.Line));
        Assert.False(problem.Fixable);
    }

    /// <summary>
    ///     Validates the options: the limit, the words that are not allowed, and the inline mappings that are.
    /// </summary>
    [Theory]
    [InlineData(16, "key: aaa bbb ccc\n  ddd eee fff\n  ggg hhh iii\n  jjj\n")]
    [InlineData(40, "key: aaa bbb ccc ddd eee fff ggg hhh iii\n  jjj\n")]
    [InlineData(44, "key: aaa bbb ccc ddd eee fff ggg hhh iii jjj\n")]
    public void LineLengthRule_Fix_MaxOption_SetsTheWidth(int max, string expected)
    {
        // Arrange: a line of 45 characters
        const string text = "key: aaa bbb ccc ddd eee fff ggg hhh iii jjj\n";

        // Act: fix with the limit
        var fixedText = FixedLines(text, max);

        // Assert: broken to the limit; a line at the limit is left alone
        Assert.Equal(expected, fixedText);
    }

    /// <summary>
    ///     Validates that, with the default limit of eighty, a long line is broken at the last space that keeps it
    ///     within eighty characters.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_DefaultMax_BreaksAtEighty()
    {
        // Arrange: a value of twenty words of four characters
        var words = string.Join(' ', Enumerable.Repeat("word", 20));

        // Act: fix with no options, the default of eighty applies
        var fixedFile = FixSupport.FixOnly("key: " + words + "\n", "line-length");

        // Assert: fifteen words on the first line (79 characters), five on the second
        var lines = fixedFile.FixedText.Split('\n');
        Assert.Equal("key: " + string.Join(' ', Enumerable.Repeat("word", 15)), lines[0]);
        Assert.Equal("  " + string.Join(' ', Enumerable.Repeat("word", 5)), lines[1]);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that, with long words not allowed, a word that does not fit is never broken or quoted, and the
    ///     line is reported with the break reason.
    /// </summary>
    [Theory]
    [InlineData("key: https://example.com/aaaaaaaaaaaaaaaaaaaaaaaaaa\n")]
    [InlineData("key: \"aaaaaaaaaaaaaaaaaaaaaaaaa\"\n")]
    [InlineData("key: 'aaaaaaaaaaaaaaaaaaaaaaaaa bbb'\n")]
    public void LineLengthRule_Fix_NonBreakableWordsNotAllowed_IsReportedWithTheBreakReason(string text)
    {
        // Arrange: a value with a word that is longer than the limit

        // Act: fix with the words not allowed
        var reasons = ReportedReasons(text, 20, Flag("allow-non-breakable-words", false));

        // Assert: unchanged, with the break reason
        Assert.Equal([LineWrapPlanner.ReasonCannotBreak], reasons);
    }

    /// <summary>
    ///     Validates that a line that the options accept is not changed: an inline mapping with a long value, when
    ///     inline mappings are allowed.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_NonBreakableInlineMappingsAllowed_AcceptsTheLineAndChangesNothing()
    {
        // Arrange: a key with one long word as its value
        const string text = "key: https://example.com/aaaaaaaaaaaaaaaaaaaaaaaaaa\n";

        // Act: fix with inline mappings allowed
        var fixedFile = FixSupport.FixOnly(text, "line-length", Max(20), Flag("allow-non-breakable-inline-mappings", true));

        // Assert: unchanged, and nothing remains
        Assert.Equal(text, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that characters outside the basic plane count once, so that a line of them is not broken when
    ///     it fits in code points and is broken at the code point limit otherwise.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_AstralCharacters_AreCountedOnce()
    {
        // Arrange: three words of three characters outside the basic plane, behind a key
        const string text = "key: \U0001F600\U0001F600\U0001F600 \U0001F600\U0001F600\U0001F600 \U0001F600\U0001F600\U0001F600\n";

        // Act: fix with a limit of ten
        var fixedText = FixedLines(text, 10);

        // Assert: the first line has the key and one word (eight code points), the second two words
        Assert.Equal("key: \U0001F600\U0001F600\U0001F600\n  \U0001F600\U0001F600\U0001F600 \U0001F600\U0001F600\U0001F600\n", fixedText);
    }

    /// <summary>
    ///     Validates that several documents are fixed one by one.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_SeveralDocuments_AreFixedIndependently()
    {
        // Arrange: two documents with a long value each
        const string text = "k: aaa bbb ccc ddd\n---\nk: eee fff ggg hhh iii jjj\n";

        // Act: fix with a limit of 16
        var fixedText = FixedLines(text, 16);

        // Assert: both are broken
        Assert.Equal("k: aaa bbb ccc\n  ddd\n---\nk: eee fff ggg\n  hhh iii jjj\n", fixedText);
    }

    /// <summary>
    ///     Validates that the empty file, a file within the limit, and a rule disabled by a directive are not
    ///     changed.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("key: aaa\n")]
    [InlineData("# yamllint disable rule:line-length\nkey: aaa bbb ccc ddd eee fff ggg hhh iii jjj\n")]
    public void LineLengthRule_Fix_NothingToDo_LeavesTheTextUnchanged(string text)
    {
        // Arrange: a document without a reported long line

        // Act: fix with a limit of 20
        var fixedFile = FixSupport.FixOnly(text, "line-length", Max(20));

        // Assert: unchanged
        Assert.Equal(text, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that a document with a syntax error is not changed.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_SyntaxError_LeavesTheTextUnchanged()
    {
        // Arrange: an unclosed flow sequence with a long line
        const string text = "key: [aaa bbb ccc ddd eee fff ggg hhh iii jjj\n";

        // Act: fix with a limit of 20
        var fixedFile = FixSupport.FixOnly(text, "line-length", Max(20));

        // Assert: unchanged
        Assert.Equal(text, fixedFile.FixedText);
    }

    /// <summary>
    ///     Validates that fixing again changes nothing, and that only the literal line is left, for one document that
    ///     uses many of the forms at once.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_MixedDocument_IsStableAndLeavesOnlyTheLiteralLine()
    {
        // Arrange: a document with a comment, a plain value, a quoted value, a flow collection, a folded scalar,
        // and a literal scalar, all too long for a limit of 24
        var text = Yaml.Lines(
            "# aaa bbb ccc ddd eee fff ggg hhh iii",
            "plain: aaa bbb ccc ddd eee fff ggg hhh iii",
            "quoted: \"aaa bbb ccc ddd eee fff ggg hhh iii\"",
            "flow: [aaa, bbb, ccc, ddd, eee, fff, ggg, hhh]",
            "folded: >",
            "  aaa bbb ccc ddd eee fff ggg hhh iii",
            "literal: |",
            "  aaa bbb ccc ddd eee fff ggg hhh iii");

        // Act: fix with only this rule enabled (the shared checks verify the data and the stability)
        var fixedFile = FixSupport.FixOnly(text, "line-length", Max(24));

        // Assert: only the literal line remains, with its reason, and every other line is within the limit
        var refused = Assert.Single(fixedFile.RefusedFixes);
        Assert.Equal(LineWrapPlanner.ReasonLiteral, refused.Reason);
        Assert.Equal(refused.Line, Assert.Single(fixedFile.RemainingProblems).Line);
        Assert.All(
            fixedFile.FixedText.Split('\n').Where(line => line != "  aaa bbb ccc ddd eee fff ggg hhh iii"),
            line => Assert.True(line.Length <= 24, line));
    }

    /// <summary>
    ///     Fixes a text with only this rule enabled and the unsafe fixes, checks that the data is unchanged and that a
    ///     second run changes nothing, and returns the fixed file.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="max">The limit of the line length.</param>
    /// <param name="options">More options as pairs of name and value.</param>
    /// <returns>The fixed file.</returns>
    private static FixedFile FixUnsafe(string text, int max, params (string Name, OptionValue Value)[] options) =>
        FixSupport.FixChecked(text, FixSupport.Only("line-length", [Max(max), .. options]), unsafeFixes: true);

    /// <summary>
    ///     Validates that, with the unsafe fixes, a double-quoted value with escaped line feeds becomes a folded block
    ///     in which each line feed is a blank line, and that the default run leaves it double-quoted.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_UnsafeQuotedValueWithLineFeeds_BecomesFoldedBlock()
    {
        // Arrange: the message of the experiment
        var text = Yaml.Lines(
            "---",
            "message: \"First line of a message that is long enough to need a fix when it is written out on one line.\\n"
                + "Second line of the message, which is also quite long.\\n\\nThird paragraph.\\n\"");

        // Act: fix with a limit of 120 and the unsafe fixes, and without them
        var folded = FixUnsafe(text, 120);
        var safe = FixSupport.FixOnly(text, "line-length", Max(120));

        // Assert: the folded block with the same value; the safe run keeps the double quotes
        Assert.Equal(
            Yaml.Lines(
                "---",
                "message: >",
                "  First line of a message that is long enough to need a fix when it is written out on one line.",
                string.Empty,
                "  Second line of the message, which is also quite long.",
                string.Empty,
                string.Empty,
                "  Third paragraph."),
            folded.FixedText);
        Assert.Empty(folded.RemainingProblems);
        Assert.StartsWith("---\nmessage: \"First line", safe.FixedText, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a fold keeps the anchor and the tag in front of the header, in a sequence entry and behind a
    ///     key, and adds the indentation indicator for a value that starts with spaces.
    /// </summary>
    [Theory]
    [InlineData("a: &x !!str \"aaa bbb ccc ddd eee fff\\nggg\"\n", "a: &x !!str >-\n  aaa bbb ccc ddd eee fff\n\n  ggg\n")]
    [InlineData("- 'aaa bbb ccc ddd eee fff ggg hhh\n\n  iii'\n", "- >-\n  aaa bbb ccc ddd eee fff ggg\n  hhh\n\n  iii\n")]
    [InlineData("k:\n  - key: \"  aaa bbb ccc ddd\\nx\"\n", "k:\n  - key: >2-\n        aaa bbb ccc ddd\n      x\n")]
    public void LineLengthRule_Fix_UnsafeFold_KeepsAnchorTagAndIndentation(string text, string expected)
    {
        // Arrange: a quoted value with a line feed whose line is too long for 30

        // Act: fix with the unsafe fixes
        var folded = FixUnsafe(text, 30);

        // Assert: the folded block, with the anchor, the tag, and the indicator where they belong
        Assert.Equal(expected, folded.FixedText);
    }

    /// <summary>
    ///     Validates that, with the unsafe fixes, a quoted value is not folded when a folded block cannot hold it
    ///     exactly or within the limits, and is wrapped in place instead: inside a flow collection, with a carriage
    ///     return, a line separator, or a bell, with a line that ends in a space, with more blank lines than the
    ///     empty-lines rule allows, when a comment is behind the line where the scalar ends, when a block that keeps
    ///     its final line breaks is followed by a blank line or ends the file, and when a comment line below is
    ///     indented as deep as the content of the block would be.
    /// </summary>
    [Theory]
    [InlineData("k: [\"aaa bbb ccc ddd eee fff\\nggg\"]\n")]
    [InlineData("k: \"aaa bbb ccc ddd eee fff\\rggg\"\n")]
    [InlineData("k: \"aaa bbb ccc ddd eee fff\\Lggg\"\n")]
    [InlineData("k: \"aaa bbb ccc ddd eee fff\\aggg\"\n")]
    [InlineData("k: \"aaa bbb ccc ddd eee fff \\nggg\"\n")]
    [InlineData("k: \"aaa bbb ccc ddd eee fff\\n\\n\\nggg\"\n")]
    [InlineData("k: \"aaa bbb ccc ddd eee fff\n\n  ggg\"  # c\n")]
    [InlineData("k: \"aaa bbb ccc ddd eee fff\\n\\n\"\n\nb: 1\n")]
    [InlineData("k: \"aaa bbb ccc ddd eee fff\\n\\n\"\n")]
    [InlineData("k: \"aaa bbb ccc ddd eee fff\\nggg\"\n    # c\nb: 1\n")]
    public void LineLengthRule_Fix_UnsafeFoldRefusals_AreWrappedInPlace(string text)
    {
        // Arrange: settings with the line-length rule at 20 and the empty-lines rule at 2
        var settings = FixSupport.Only("line-length", Max(20))
            .WithRule("empty-lines", RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Integer(2))));

        // Act: fix with the unsafe fixes
        var fixedFile = FixSupport.FixChecked(text, settings, unsafeFixes: true);

        // Assert: no folded block was written, and the long line was broken in place
        Assert.DoesNotContain(">", fixedFile.FixedText, StringComparison.Ordinal);
        Assert.NotEqual(text, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that without unsafe fixes the in-place wrap of a quoted value with line feeds is the safe fix,
    ///     and that with them the fold is the unsafe fix.
    /// </summary>
    [Fact]
    public void LineLengthRule_Analyze_QuotedWithLineFeeds_PrefersInPlaceWrapUnlessUnsafe()
    {
        // Arrange: a double-quoted value with an escaped line feed, too long for 20
        var text = Yaml.Lines("k: \"aaa bbb ccc ddd eee fff\\nggg\"");

        // Act: analyze without and with the unsafe fixes
        var safe = Assert.Single(Analyze(text, FixContext.Default, Max(20)));
        var withUnsafe = Assert.Single(Analyze(text, new FixContext("\n") { UnsafeFixes = true }, Max(20)));

        // Assert: the safe fix keeps the double quotes; the unsafe fix writes the folded block
        Assert.Equal(FixSafety.Safe, safe.Safety);
        Assert.Equal("k: \"aaa bbb ccc ddd\n  eee fff\\nggg\"\n", RuleFixing.Apply(text, [safe]));
        Assert.Equal(FixSafety.Unsafe, withUnsafe.Safety);
        Assert.Equal("k: >-\n  aaa bbb ccc ddd\n  eee fff\n\n  ggg\n", RuleFixing.Apply(text, [withUnsafe]));
    }

    /// <summary>
    ///     Validates that, with the unsafe fixes, the fold of a quoted value carries the breaks in place as its
    ///     fallback, and that without them the fix has no fallback.
    /// </summary>
    [Fact]
    public void LineLengthRule_Analyze_UnsafeFold_HasTheInPlaceWrapAsFallback()
    {
        // Arrange: a double-quoted value with an escaped line feed, too long for 20
        var text = Yaml.Lines("k: \"aaa bbb ccc ddd eee fff\\nggg\"");

        // Act: analyze with and without the unsafe fixes
        var withUnsafe = Assert.Single(Analyze(text, new FixContext("\n") { UnsafeFixes = true }, Max(20)));
        var safe = Assert.Single(Analyze(text, FixContext.Default, Max(20)));

        // Assert: the unsafe fold has the in-place wrap as its fallback; the safe fix has none
        Assert.Equal(FixSafety.Unsafe, withUnsafe.Safety);
        Assert.Equal("k: \"aaa bbb ccc ddd\n  eee fff\\nggg\"\n", RuleFixing.Apply(text, [new RuleFix(withUnsafe.Finding, withUnsafe.Fallback)]));
        Assert.Empty(safe.Fallback);
    }

    /// <summary>
    ///     Validates that a run with the unsafe fixes leaves no more long lines than a run without them, also when the
    ///     fold of a quoted value is refused, and keeps the data.
    /// </summary>
    [Theory]
    [InlineData("k: \"aaa bbb ccc ddd eee fff\\n\\n\"\n\nb: 1\n")]
    [InlineData("k: \"aaa bbb ccc ddd eee fff\\n\\n\"\n")]
    [InlineData("k: \"aaa bbb ccc ddd eee fff\\nggg\"\n    # c\nb: 1\n")]
    [InlineData("k: \"aaa bbb ccc ddd eee fff\\nggg\"\n")]
    [InlineData("k: 'aaa bbb ccc ddd eee fff'\n")]
    [InlineData("---\nmessage: \"First line of the message, long enough to wrap.\\nSecond line.\\n\\nThird line.\\n\"\n")]
    public void LineLengthRule_Fix_UnsafeFixes_FixEveryLineThatTheDefaultRunFixes(string text)
    {
        // Arrange: settings with the line-length rule at 20 and the empty-lines rule at 2
        var settings = FixSupport.Only("line-length", Max(20))
            .WithRule("empty-lines", RuleSettings.Enable(RuleLevel.Error, ("max", OptionValue.Integer(2))));

        // Act: fix with and without the unsafe fixes (the shared checks verify that the data is the same)
        var withUnsafe = FixSupport.FixChecked(text, settings, unsafeFixes: true);
        var safe = FixSupport.FixChecked(text, settings, unsafeFixes: false);

        // Assert: the unsafe run leaves no more long lines than the default run
        Assert.True(
            withUnsafe.RemainingProblems.Count(problem => problem.RuleId == "line-length")
                <= safe.RemainingProblems.Count(problem => problem.RuleId == "line-length"),
            withUnsafe.FixedText);
        Assert.DoesNotContain(withUnsafe.RefusedFixes, refused => refused.RuleId == "line-length" && refused.Reason.Contains("data", StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that a quoted value that only a fold can shorten has an unsafe fix, so that a default run reports
    ///     its problem as fixable with the unsafe fixes, and a run with them folds it.
    /// </summary>
    [Fact]
    public void LineLengthRule_Fix_OnlyTheFoldFits_IsUnsafeFixable()
    {
        // Arrange: two long words joined by an escaped line feed, with long words not allowed
        var text = Yaml.Lines("k: \"" + new string('a', 24) + "\\n" + new string('b', 24) + "\"");
        var settings = FixSupport.Only("line-length", Max(30), Flag("allow-non-breakable-words", false));

        // Act: analyze, lint, and fix with the unsafe fixes
        var fix = Assert.Single(Analyze(text, FixContext.Default, Max(30), Flag("allow-non-breakable-words", false)));
        var problem = Assert.Single(FixSupport.Lint(text, settings));
        var folded = FixUnsafe(text, 30, Flag("allow-non-breakable-words", false));

        // Assert: an unsafe fix, a problem that only the unsafe fixes repair, and the folded block
        Assert.Equal(FixSafety.Unsafe, fix.Safety);
        Assert.Equal((false, true), (problem.Fixable, problem.UnsafeFixable));
        Assert.Equal(Yaml.Lines("k: >-", "  " + new string('a', 24), string.Empty, "  " + new string('b', 24)), folded.FixedText);
    }

    /// <summary>
    ///     Validates that, with the unsafe fixes, a value that neither a break nor a fold can shorten is reported with
    ///     the reason why the fold was not possible.
    /// </summary>
    [Theory]
    [InlineData("\\r\\n", "the value has a character that a folded block cannot hold")]
    [InlineData("\\a\\n", "the value has a character that a folded block cannot hold")]
    [InlineData("\\L\\n", "the value has a character that a folded block cannot hold")]
    [InlineData("\\t\\n", "a line of the value ends in a space or tab")]
    public void LineLengthRule_Fix_UnsafeFoldNotPossible_ReportsWhy(string separator, string foldReason)
    {
        // Arrange: two long words joined by the separator and a line feed, with long words not allowed
        var text = Yaml.Lines("k: \"" + new string('a', 24) + separator + new string('b', 24) + "\"");
        var settings = FixSupport.Only("line-length", Max(30), Flag("allow-non-breakable-words", false));

        // Act: fix with the unsafe fixes
        var fixedFile = FixSupport.FixChecked(text, settings, unsafeFixes: true);

        // Assert: unchanged, with the reason that names why the fold was not possible
        var refused = Assert.Single(fixedFile.RefusedFixes);
        Assert.Equal(text, fixedFile.FixedText);
        Assert.Equal($"no break at a single space makes every line fit, and {foldReason}; shorten the text by hand", refused.Reason);
    }
}
