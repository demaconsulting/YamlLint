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
///     Unit tests for <see cref="IndentationRule"/>.
/// </summary>
/// <remarks>
///     The expected findings are the output of yamllint 1.38 for the same texts, which was compared with the tool on
///     the texts of these tests, on the YAML files of the repository, and on generated variants of them, with the
///     default options and with several others. A finding is written as <c>line:column message</c>, without the
///     prefix <c>wrong indentation: </c>, and findings are separated by <c>|</c>. Documents are built from lines
///     where line endings and a missing final line feed matter. Directive comments are applied by the linting
///     engine, not by the rule; the engine tests cover them.
/// </remarks>
public class IndentationRuleTests
{
    /// <summary>
    ///     The start of every message of the rule.
    /// </summary>
    private const string Prefix = "wrong indentation: ";

    /// <summary>
    ///     Creates the rule from the given options.
    /// </summary>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The creation result.</returns>
    private static RuleCreation Create(params (string Name, OptionValue Value)[] options) =>
        IndentationRule.Descriptor.Create(options.ToDictionary(o => o.Name, o => o.Value));

    /// <summary>
    ///     Creates the rule from the options as they are written in a configuration.
    /// </summary>
    /// <param name="spaces">The value of <c>spaces</c>: a whole number or <c>consistent</c>.</param>
    /// <param name="sequences">The value of <c>indent-sequences</c>: <c>true</c>, <c>false</c>, <c>whatever</c>, or <c>consistent</c>.</param>
    /// <param name="strings">The value of <c>check-multi-line-strings</c>.</param>
    /// <returns>The rule.</returns>
    private static IndentationRule CreateRule(string spaces, string sequences, bool strings)
    {
        OptionValue spacesValue = int.TryParse(spaces, out var number) ? OptionValue.Integer(number) : OptionValue.Text(spaces);
        OptionValue sequencesValue = sequences switch
        {
            "true" => OptionValue.Boolean(true),
            "false" => OptionValue.Boolean(false),
            _ => OptionValue.Text(sequences)
        };
        var creation = Create(
            ("spaces", spacesValue),
            ("indent-sequences", sequencesValue),
            ("check-multi-line-strings", OptionValue.Boolean(strings)));
        return Assert.IsType<IndentationRule>(creation.Rule);
    }

    /// <summary>
    ///     Checks a text with a rule created with the given options.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="spaces">The value of <c>spaces</c>.</param>
    /// <param name="sequences">The value of <c>indent-sequences</c>.</param>
    /// <param name="strings">The value of <c>check-multi-line-strings</c>.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(
        string text,
        string spaces = "consistent",
        string sequences = "true",
        bool strings = false) =>
        [.. CreateRule(spaces, sequences, strings).Check(SourceDocument.Create(text))];

    /// <summary>
    ///     Writes findings as <c>line:column message</c> separated by <c>|</c>, without the common message prefix.
    /// </summary>
    /// <param name="findings">The findings.</param>
    /// <returns>The text, empty for no findings.</returns>
    private static string Describe(IEnumerable<RuleFinding> findings)
    {
        var findingList = findings.ToList();
        Assert.All(findingList, f => Assert.StartsWith(Prefix, f.Message, StringComparison.Ordinal));
        return string.Join("|", findingList.Select(f => $"{f.Line}:{f.Column} {f.Message[Prefix.Length..]}"));
    }

    /// <summary>
    ///     Checks a text and compares the findings with the expected ones.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="spaces">The value of <c>spaces</c>.</param>
    /// <param name="sequences">The value of <c>indent-sequences</c>.</param>
    /// <param name="strings">The value of <c>check-multi-line-strings</c>.</param>
    /// <param name="expected">The expected findings in the form that <see cref="Describe"/> writes.</param>
    private static void AssertFindings(string text, string spaces, string sequences, bool strings, string expected)
    {
        // Arrange: the text and the options

        // Act: check with the options
        var findings = Check(text, spaces, sequences, strings);

        // Assert: the findings are the expected ones
        Assert.Equal(expected, Describe(findings));
    }

    /// <summary>
    ///     Validates that the keys of block mappings are compared with the indentation of their level.
    /// </summary>
    [Theory]
    [InlineData("a:\n  b:\n    c: 1\n  d: 2\ne: 3\n", "consistent", "true", false, "")]
    [InlineData("a:\n   b: 1\n", "consistent", "true", false, "")]
    [InlineData("a:\n  b: 1\nc:\n    d: 2\n", "consistent", "true", false, "4:5 expected 2 but found 4")]
    [InlineData("a:\n  b:\n      c: 1\n  d: 2\n", "consistent", "true", false, "3:7 expected 4 but found 6")]
    [InlineData("a:\n    b: 1\nc:\n    d: 2\n", "4", "true", false, "")]
    [InlineData("a:\n  b: 1\nc:\n    d: 2\n", "2", "true", false, "4:5 expected 2 but found 4")]
    [InlineData("a:\n    b:\n        c: 1\n", "2", "true", false, "2:5 expected 2 but found 4|3:9 expected 6 but found 8")]
    [InlineData("a:\n b: 1\n", "1", "true", false, "")]
    [InlineData("a:\n        b: 1\n", "8", "true", false, "")]
    [InlineData("a: 1\nb: 2\nc: 3\n", "consistent", "true", false, "")]
    [InlineData("  a: 1\n  b: 2\n", "consistent", "true", false, "1:3 expected 0 but found 2")]
    [InlineData("a:\n  value\nb:\n      value\n", "consistent", "true", false, "4:7 expected 2 but found 6")]
    public void IndentationRule_Check_BlockMappings_ReportsWrongIndentation(string text, string spaces, string sequences, bool strings, string expected)
    {
        // Arrange, act, and assert: a block mapping text and the spaces option; the findings are compared with those of yamllint 1.38
        AssertFindings(text, spaces, sequences, strings, expected);
    }

    /// <summary>
    ///     Validates that the entries of block sequences and the content after a hyphen are compared with their level.
    /// </summary>
    [Theory]
    [InlineData("- a\n- b\n- c\n", "consistent", "true", false, "")]
    [InlineData("- a\n - b\n  - c\n", "consistent", "true", false, "")]
    [InlineData("- - a\n  - b\n- - c\n", "consistent", "true", false, "")]
    [InlineData("- - a\n   - b\n", "consistent", "true", false, "")]
    [InlineData("-\n  - a\n  -\n    - b\n", "consistent", "true", false, "")]
    [InlineData("- a: 1\n  b: 2\n- c: 3\n", "consistent", "true", false, "")]
    [InlineData("-\n- a\n-\n", "consistent", "true", false, "")]
    [InlineData("-\n  a\n-\n  b: 1\n", "consistent", "true", false, "")]
    [InlineData("-\n   a\n-\n  b: 1\n", "consistent", "true", false, "4:3 expected 3 but found 2")]
    [InlineData("-   a\n-     b\n", "consistent", "true", false, "")]
    [InlineData("- - - a\n    - b\n  - c\n", "consistent", "true", false, "")]
    [InlineData("-\n    - a\n-\n    - b\n", "4", "true", false, "")]
    public void IndentationRule_Check_BlockSequences_ReportsWrongIndentation(string text, string spaces, string sequences, bool strings, string expected)
    {
        // Arrange, act, and assert: a block sequence text; the findings are compared with those of yamllint 1.38
        AssertFindings(text, spaces, sequences, strings, expected);
    }

    /// <summary>
    ///     Validates that, with <c>indent-sequences: true</c>, a sequence that is the value of a key has to be indented.
    /// </summary>
    [Theory]
    [InlineData("a:\n  - x\n  - y\nb:\n  - z\n", "consistent", "true", false, "")]
    [InlineData("a:\n- x\n- y\nb:\n- z\n", "consistent", "true", false, "2:1 expected at least 1|5:1 expected at least 1")]
    [InlineData("a:\n- x\nb:\n  - y\n", "2", "true", false, "2:1 expected 2 but found 0")]
    [InlineData("a:\n  - x\nb:\n- y\n", "consistent", "true", false, "4:1 expected 2 but found 0")]
    [InlineData("a:\n    - x\nb:\n    - y\n", "4", "true", false, "")]
    [InlineData("a:\n  - x\nb:\n  - y\n", "4", "true", false, "2:3 expected 4 but found 2|4:3 expected 4 but found 2")]
    [InlineData("a: &s\n  - 1\nb: &t\n- 3\n", "consistent", "true", false, "4:1 expected 2 but found 0")]
    public void IndentationRule_Check_IndentSequencesTrue_RequiresIndentedSequences(string text, string spaces, string sequences, bool strings, string expected)
    {
        // Arrange, act, and assert: a sequence under a key, indented or not; the findings are compared with those of yamllint 1.38
        AssertFindings(text, spaces, sequences, strings, expected);
    }

    /// <summary>
    ///     Validates that, with <c>indent-sequences: false</c>, a sequence that is the value of a key must not be indented.
    /// </summary>
    [Theory]
    [InlineData("a:\n  - x\n  - y\n", "consistent", "false", false, "2:3 expected 0 but found 2")]
    [InlineData("a:\n- x\n- y\nb:\n- z\n", "consistent", "false", false, "")]
    [InlineData("a:\n- x\nb:\n  - y\n", "consistent", "false", false, "4:3 expected 0 but found 2")]
    [InlineData("a:\n- - x\n  - y\n- z\nb: 1\n", "consistent", "false", false, "")]
    [InlineData("a:\n  - b:\n    - c\n    - d\n  - e\n", "consistent", "false", false, "2:3 expected 0 but found 2")]
    [InlineData("a:\n- b: 1\n  c: 2\n- d: 3\ne: 4\n", "consistent", "false", false, "")]
    [InlineData("a:\n- b:\n  - c\n  - d\n- e\n", "consistent", "false", false, "")]
    [InlineData("a:\n- &x b\n- !!str c\n- &y\n  d\n", "consistent", "false", false, "")]
    [InlineData("a: !!seq\n- 1\nb: &t !!seq\n  - 2\n", "consistent", "false", false, "4:3 expected 3 but found 2")]
    public void IndentationRule_Check_IndentSequencesFalse_RequiresUnindentedSequences(string text, string spaces, string sequences, bool strings, string expected)
    {
        // Arrange, act, and assert: a sequence under a key, indented or not; the findings are compared with those of yamllint 1.38
        AssertFindings(text, spaces, sequences, strings, expected);
    }

    /// <summary>
    ///     Validates that, with <c>indent-sequences: whatever</c>, a sequence may be indented or not, in any mix.
    /// </summary>
    [Theory]
    [InlineData("a:\n  - x\nb:\n- y\nc:\n   - z\n", "consistent", "whatever", false, "6:4 expected 2 but found 3")]
    [InlineData("a:\n- x\nb:\n  - y\nc:\n    - z\n", "consistent", "whatever", false, "6:5 expected 2 but found 4")]
    [InlineData("- a:\n  - x\n  - y\n  b: 1\n- c:\n    - z\n", "consistent", "whatever", false, "")]
    public void IndentationRule_Check_IndentSequencesWhatever_AcceptsBoth(string text, string spaces, string sequences, bool strings, string expected)
    {
        // Arrange, act, and assert: sequences under keys, indented or not, in any mix; the findings are compared with those of yamllint 1.38
        AssertFindings(text, spaces, sequences, strings, expected);
    }

    /// <summary>
    ///     Validates that, with <c>indent-sequences: consistent</c>, the first sequence under a key decides for the document.
    /// </summary>
    [Theory]
    [InlineData("a:\n  - x\nb:\n- y\n", "consistent", "consistent", false, "4:1 expected 2 but found 0")]
    [InlineData("a:\n- x\nb:\n  - y\n", "consistent", "consistent", false, "4:3 expected 0 but found 2")]
    [InlineData("a:\n- x\nb:\n- y\n", "consistent", "consistent", false, "")]
    [InlineData("a:\n  - x\nb:\n  - y\n", "consistent", "consistent", false, "")]
    public void IndentationRule_Check_IndentSequencesConsistent_RequiresTheSameWay(string text, string spaces, string sequences, bool strings, string expected)
    {
        // Arrange, act, and assert: sequences under keys, indented or not, in any mix; the findings are compared with those of yamllint 1.38
        AssertFindings(text, spaces, sequences, strings, expected);
    }

    /// <summary>
    ///     Validates that the lines inside flow collections and their closing brackets are checked.
    /// </summary>
    [Theory]
    [InlineData("a: [1, 2, 3]\nb: {x: 1, y: 2}\n", "consistent", "true", false, "")]
    [InlineData("a: [\n  1, 2,\n  3\n]\nb: {\n  x: 1,\n  y: 2\n}\n", "consistent", "true", false, "")]
    [InlineData("a: [\n   1, 2,\n 3\n  ]\nb: {\n x: 1,\n    y: 2\n   }\n", "consistent", "true", false, "3:2 expected 3 but found 1|4:3 expected 0 but found 2|6:2 expected 3 but found 1|7:5 expected 3 but found 4|8:4 expected 0 but found 3")]
    [InlineData("a:\n  - [\n      1, 2\n    ]\n  - {\n      x: 1\n    }\n", "consistent", "true", false, "3:7 expected 4 but found 6|4:5 expected 2 but found 4|6:7 expected 4 but found 6|7:5 expected 2 but found 4")]
    [InlineData("a: [\n  [1, 2],\n  {x: [3,\n      4]},\n  5\n]\n", "consistent", "true", false, "4:7 expected 7 but found 6")]
    [InlineData("a: [1, 2,\n  3]\nb: [1,\n      2]\n", "consistent", "true", false, "2:3 expected 4 but found 2|4:7 expected 4 but found 6")]
    [InlineData("[\n  1,\n  2\n]\n", "consistent", "true", false, "")]
    [InlineData("{\n  a: 1,\n  b: [\n    2,\n    3\n  ]\n}\n", "consistent", "true", false, "")]
    [InlineData("{a: 1,\n b: 2}\n", "consistent", "true", false, "")]
    [InlineData("a: []\nb: {}\nc: [\n]\nd: {\n}\n", "consistent", "true", false, "")]
    [InlineData("- [a, b,\n   c]\n- {a: 1,\n   b: 2}\n", "consistent", "true", false, "")]
    [InlineData("[a: 1,\n b: 2]\n", "consistent", "true", false, "")]
    [InlineData("a: [\n  1\n  ]\nb: {\n  x: 1\n   }\n", "consistent", "true", false, "3:3 expected 0 but found 2|6:4 expected 0 but found 3")]
    [InlineData("a: [\"x\",\n  'y']\n", "consistent", "true", false, "2:3 expected 4 but found 2")]
    [InlineData("a: [\n    1,\n    2\n]\n", "4", "true", false, "")]
    [InlineData("a: [\n  1,\n  2\n]\n", "4", "true", false, "2:3 expected 4 but found 2|3:3 expected 4 but found 2")]
    [InlineData("  a: [\n    1\n  ]\n", "consistent", "true", false, "1:3 expected 0 but found 2")]
    [InlineData("a: [ # c\n  1, # c\n  # c\n  2\n]\n", "consistent", "true", false, "")]
    public void IndentationRule_Check_FlowCollections_ReportsWrongIndentation(string text, string spaces, string sequences, bool strings, string expected)
    {
        // Arrange, act, and assert: flow collections on one line and on several lines; the findings are compared with those of yamllint 1.38
        AssertFindings(text, spaces, sequences, strings, expected);
    }

    /// <summary>
    ///     Validates that mappings with explicit keys (question marks) are checked.
    /// </summary>
    [Theory]
    [InlineData("? a\n: b\n? c\n:\n  d\n? - x\n  - y\n: - z\n", "consistent", "true", false, "")]
    [InlineData("? a\n:   b\n?\n   c\n:\n    d\n", "consistent", "true", false, "4:4 expected 4 but found 3")]
    [InlineData("? - a\n  - b\n: v\n", "consistent", "true", false, "")]
    [InlineData("a:\n  b: 1\n? c\n:\n   d\n", "consistent", "true", false, "5:4 expected 2 but found 3")]
    [InlineData("? |\n    key\n: |\n    value\n", "consistent", "true", true, "")]
    [InlineData("- ? |\n      key\n  : |\n      val\n", "4", "true", true, "2:7 expected 8 but found 6|4:7 expected 8 but found 6")]
    public void IndentationRule_Check_ExplicitKeys_ReportsWrongIndentation(string text, string spaces, string sequences, bool strings, string expected)
    {
        // Arrange, act, and assert: mappings whose keys and values start with the indicators; the findings are compared with those of yamllint 1.38
        AssertFindings(text, spaces, sequences, strings, expected);
    }

    /// <summary>
    ///     Validates that an anchor or a tag that ends its line does not change the indentation of the value after it.
    /// </summary>
    [Theory]
    [InlineData("a: &x\n  b: 1\nc: *x\nd:\n  - *x\n  -   *x\n", "consistent", "true", false, "")]
    [InlineData("a: &x\n  value\nb: !!str\n  value\nc: &y !!str\n    value\n", "consistent", "true", false, "6:5 expected 3 but found 4")]
    [InlineData("a: !!map\n  b: 1\nc: !!seq\n- 1\n- 2\nd: !!set\n    ? x\n", "consistent", "true", false, "4:1 expected 2 but found 0|7:5 expected 2 but found 4")]
    [InlineData("a: &x\nb: 1\n", "consistent", "true", false, "")]
    [InlineData("a: &x\n      b: 1\nc: &y\n  d: 1\n", "consistent", "true", false, "4:3 expected 6 but found 2")]
    [InlineData("- &x\n  a: 1\n- !!map\n    b: 2\n", "consistent", "true", false, "4:5 expected 2 but found 4")]
    [InlineData("- &x a\n- &y\n  b\n", "consistent", "true", false, "")]
    public void IndentationRule_Check_AnchorOrTagBeforeValue_ReportsWrongIndentation(string text, string spaces, string sequences, bool strings, string expected)
    {
        // Arrange, act, and assert: values that start with an anchor or a tag; the findings are compared with those of yamllint 1.38
        AssertFindings(text, spaces, sequences, strings, expected);
    }

    /// <summary>
    ///     Validates that, by default, the continuation lines of scalars are not checked.
    /// </summary>
    [Theory]
    [InlineData("a: word1\n  word2\n   word3\n", "consistent", "true", false, "")]
    public void IndentationRule_Check_MultiLineStringsOff_ReportsNothingForContinuationLines(string text, string spaces, string sequences, bool strings, string expected)
    {
        // Arrange, act, and assert: a plain scalar that continues on indented lines; the findings are compared with those of yamllint 1.38
        AssertFindings(text, spaces, sequences, strings, expected);
    }

    /// <summary>
    ///     Validates that, with <c>check-multi-line-strings</c>, the continuation lines of plain and quoted scalars are indented like the first line of the text.
    /// </summary>
    [Theory]
    [InlineData("a: word1\n  word2\n   word3\nb:\n  word1\n   word2\n  word3\n", "consistent", "true", true, "2:3 expected 3 but found 2|6:4 expected 2 but found 3")]
    [InlineData("- word1\n  word2\n-   word3\n   word4\n", "consistent", "true", true, "4:4 expected 4 but found 3")]
    [InlineData("a: \"x\n   y\n  z\"\nb:\n  \"x\n  y\"\n", "consistent", "true", true, "2:4 expected 4 but found 3|3:3 expected 4 but found 2|6:3 expected 3 but found 2")]
    [InlineData("a: 'x\n   y\n  z'\nb: 'x\n\n  y'\n", "consistent", "true", true, "2:4 expected 4 but found 3|3:3 expected 4 but found 2|6:3 expected 4 but found 2")]
    [InlineData("a: ''\nb: \"\"\nc:\n  ''\n", "consistent", "true", true, "")]
    [InlineData("a: \"x\n\n  y\"\n", "consistent", "true", true, "3:3 expected 4 but found 2")]
    [InlineData("a: x\n\n  y\n", "consistent", "true", true, "3:3 expected 3 but found 2")]
    [InlineData("foo\n  bar\n", "consistent", "true", true, "2:3 expected 0 but found 2")]
    [InlineData("\"foo\n  bar\"\n", "consistent", "true", true, "2:3 expected 1 but found 2")]
    public void IndentationRule_Check_MultiLineStringsOn_PlainAndQuoted_ChecksContinuationLines(string text, string spaces, string sequences, bool strings, string expected)
    {
        // Arrange, act, and assert: plain, double-quoted, and single-quoted scalars that continue on further lines; the findings are compared with those of yamllint 1.38
        AssertFindings(text, spaces, sequences, strings, expected);
    }

    /// <summary>
    ///     Validates that, with <c>check-multi-line-strings</c>, the content of literal and folded scalars is indented by the number of spaces from its parent.
    /// </summary>
    [Theory]
    [InlineData("- |\n  x\n  y\n-   |\n      x\n", "consistent", "true", true, "5:7 expected 4 but found 6")]
    [InlineData("a: >\n  x\n  y\n\n  z\nb: >-\n    x\n    y\n", "consistent", "true", true, "7:5 expected 2 but found 4|8:5 expected 2 but found 4")]
    [InlineData("- >\n    x\n    y\n- >\n  z\n   w\n", "consistent", "true", true, "5:3 expected 4 but found 2|6:4 expected 4 but found 3")]
    [InlineData("a: |2\n    x\n   y\nb: |+\n  x\n\nc: >-\n\n  x\n", "consistent", "true", true, "3:4 expected 4 but found 3|5:3 expected 4 but found 2|9:3 expected 4 but found 2")]
    [InlineData("a: |\n\n\n  x\n\nb: 1\n", "consistent", "true", true, "")]
    [InlineData("a: |\nb: >\nc: 1\n", "consistent", "true", true, "")]
    [InlineData("a:\n  b: |\n    x\n    y\n  c: >\n      x\n  d:\n    e: 1\n", "consistent", "true", true, "6:7 expected 4 but found 6")]
    [InlineData("a:\n  - |\n    x\n  - key: |\n      y\n      z\n", "consistent", "true", true, "3:5 expected 6 but found 4")]
    [InlineData("a:\n- |\n  x\n- key: |\n    y\n", "consistent", "false", true, "5:5 expected 2 but found 4")]
    [InlineData("a: &x |\n  x\n  y\nb: !!str >\n  z\n", "consistent", "true", true, "")]
    [InlineData("--- |\n  x\n  y\n--- >\n   a\n...\n", "consistent", "true", true, "5:4 expected 2 but found 3")]
    [InlineData("a: |\n      x\n      y\nb:\n    c: |\n        z\n", "4", "true", true, "2:7 expected 4 but found 6|3:7 expected 4 but found 6")]
    [InlineData("a: |\n    x\nb:\n  c: |\n    z\n", "2", "true", true, "2:5 expected 2 but found 4")]
    public void IndentationRule_Check_MultiLineStringsOn_BlockScalars_ChecksContent(string text, string spaces, string sequences, bool strings, string expected)
    {
        // Arrange, act, and assert: literal and folded scalars in mappings, sequences, and explicit keys; the findings are compared with those of yamllint 1.38
        AssertFindings(text, spaces, sequences, strings, expected);
    }

    /// <summary>
    ///     Validates that comments are not checked, wherever they are indented.
    /// </summary>
    [Theory]
    [InlineData("# top\na: # c\n  # c\n  b: 1 # c\n    # weird\nc:\n  - x\n        # far\n", "consistent", "true", false, "")]
    [InlineData("a:\n  # c\n  - x # c\n  # c\n  - y\n# c\nb: 1\n", "consistent", "true", false, "")]
    [InlineData("a: |\n  # not a comment\n  x\nb: 1\n", "consistent", "true", true, "")]
    public void IndentationRule_Check_Comments_AreNotChecked(string text, string spaces, string sequences, bool strings, string expected)
    {
        // Arrange, act, and assert: comments with any indentation, and a block scalar that has comment-like text; the findings are compared with those of yamllint 1.38
        AssertFindings(text, spaces, sequences, strings, expected);
    }

    /// <summary>
    ///     Validates that every document of a stream starts at column 0 and that empty and marker-only texts are accepted.
    /// </summary>
    [Theory]
    [InlineData("---\na:\n  - 1\n---\n- b\n---\nc: 1\n...\n---\nd: 2\n", "consistent", "true", false, "")]
    [InlineData("---\na:\n   b: 1\n---\n  - x\n", "consistent", "true", false, "5:3 expected 0 but found 2")]
    [InlineData("%YAML 1.1\n---\na:\n  b: 1\n", "consistent", "true", false, "")]
    [InlineData("---\na:\n    b: 1\n---\nc:\n  d: 2\n", "consistent", "true", false, "6:3 expected 4 but found 2")]
    [InlineData("---\na:\n    b: 1\n...\n---\nc:\n  d: 2\n", "4", "true", false, "7:3 expected 4 but found 2")]
    [InlineData("# comment\n", "consistent", "true", false, "")]
    [InlineData("", "consistent", "true", false, "")]
    [InlineData("\n\n", "consistent", "true", false, "")]
    [InlineData("---\n", "consistent", "true", false, "")]
    public void IndentationRule_Check_Documents_ChecksEachDocumentFromZero(string text, string spaces, string sequences, bool strings, string expected)
    {
        // Arrange, act, and assert: texts with several documents, directives, and no content; the findings are compared with those of yamllint 1.38
        AssertFindings(text, spaces, sequences, strings, expected);
    }

    /// <summary>
    ///     Validates that an unindented sequence under a key is reported as <c>expected at least</c> when the number of spaces is not known yet.
    /// </summary>
    [Theory]
    [InlineData("a:\n- b\n  - c\n", "consistent", "true", false, "2:1 expected at least 1")]
    [InlineData("a:\n- b\nc:\n- d\n", "consistent", "true", false, "2:1 expected at least 1|4:1 expected at least 1")]
    [InlineData("a:\n- b\n", "consistent", "true", false, "2:1 expected at least 1")]
    [InlineData("a:\n- b\nb:\n  c:\n  - d\n", "consistent", "true", false, "2:1 expected at least 1|5:3 expected 4 but found 2")]
    public void IndentationRule_Check_SequenceNotIndentedBeforeSpacesKnown_ReportsExpectedAtLeast(string text, string spaces, string sequences, bool strings, string expected)
    {
        // Arrange, act, and assert: an unindented sequence under a key before any nested level has shown the number of spaces; the findings are compared with those of yamllint 1.38
        AssertFindings(text, spaces, sequences, strings, expected);
    }

    /// <summary>
    ///     Validates that the text before a syntax error is checked.
    /// </summary>
    [Theory]
    [InlineData("a:\n  b: 1\n  c:\n      d: 1\n  e: 2\nf: 'x\n", "consistent", "true", false, "4:7 expected 4 but found 6")]
    [InlineData("a:\n  b:\n      c: [1, 2\nd: 3\n", "consistent", "true", false, "3:7 expected 4 but found 6")]
    [InlineData("- a\n-   b\n- c\n- 'x\n", "consistent", "true", false, "")]
    public void IndentationRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError(string text, string spaces, string sequences, bool strings, string expected)
    {
        // Arrange, act, and assert: a text that is wrong in its indentation and has a syntax error later; the findings are compared with those of yamllint 1.38
        AssertFindings(text, spaces, sequences, strings, expected);
    }

    /// <summary>
    ///     Validates that the columns count code points, so that characters outside the Basic Multilingual Plane do not shift a finding.
    /// </summary>
    [Theory]
    [InlineData("\u043A\u043B\u044E\u0447:\n  - \u0437\u043D\u0430\u0447\u0435\u043D\u0438\u0435\n   - \u0437\n", "consistent", "true", false, "")]
    [InlineData("a: [\U0001F600,\n   1]\n", "consistent", "true", false, "2:4 expected 4 but found 3")]
    [InlineData("a: \"\U0001F600\n   x\"\n", "consistent", "true", true, "2:4 expected 4 but found 3")]
    [InlineData("\U0001F600: [\n   1\n]\n", "consistent", "true", false, "")]
    [InlineData("a:\n   \U0001F600: 1\n", "consistent", "true", false, "")]
    public void IndentationRule_Check_Unicode_CountsCodePoints(string text, string spaces, string sequences, bool strings, string expected)
    {
        // Arrange, act, and assert: keys and values with Cyrillic and astral characters; the findings are compared with those of yamllint 1.38
        AssertFindings(text, spaces, sequences, strings, expected);
    }

    /// <summary>
    ///     Validates the defaults: the number of spaces is taken from the document, sequences under keys have to be
    ///     indented, and the continuation lines of scalars are not checked.
    /// </summary>
    [Fact]
    public void IndentationRule_Check_NoOptions_UsesDefaults()
    {
        // Arrange: a rule without options, and texts that tell the defaults apart
        var rule = Assert.IsType<IndentationRule>(Create().Rule);
        var consistent = Yaml.Lines("a:", "   b: 1", "c:", "   d: 2");
        var inconsistent = Yaml.Lines("a:", "   b: 1", "c:", "  d: 2");
        var indented = Yaml.Lines("a:", "  - b", "c:", "- d");
        var multiLine = Yaml.Lines("a: x", "     y");

        // Act: check the texts
        var consistentFindings = rule.Check(SourceDocument.Create(consistent)).ToList();
        var inconsistentFindings = rule.Check(SourceDocument.Create(inconsistent)).ToList();
        var indentedFindings = rule.Check(SourceDocument.Create(indented)).ToList();
        var multiLineFindings = rule.Check(SourceDocument.Create(multiLine)).ToList();

        // Assert: any one number of spaces is accepted if it is used throughout, a sequence that is not indented
        // is reported, and a continuation line is not
        Assert.Empty(consistentFindings);
        Assert.Equal("4:3 expected 3 but found 2", Describe(inconsistentFindings));
        Assert.Equal("4:1 expected 2 but found 0", Describe(indentedFindings));
        Assert.Empty(multiLineFindings);
    }

    /// <summary>
    ///     Validates that the option <c>spaces</c> sets the number of spaces of every level.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(8)]
    public void IndentationRule_Check_Spaces_SetsTheIndentationOfEveryLevel(int spaces)
    {
        // Arrange: three levels indented by the number of spaces, and the same text with one space more
        var exact = Yaml.Lines("a:", Yaml.Spaces(spaces) + "b:", Yaml.Spaces(2 * spaces) + "c: 1");
        var wider = Yaml.Lines("a:", Yaml.Spaces(spaces + 1) + "b:", Yaml.Spaces(2 * spaces + 1) + "c: 1");

        // Act: check both with the option
        var exactFindings = Check(exact, spaces.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var widerFindings = Check(wider, spaces.ToString(System.Globalization.CultureInfo.InvariantCulture));

        // Assert: the exact text is accepted; in the wider text the first level is reported, and the second
        // level, which follows the first, is not
        Assert.Empty(exactFindings);
        Assert.Equal($"2:{spaces + 2} expected {spaces} but found {spaces + 1}", Describe(widerFindings));
    }

    /// <summary>
    ///     Validates that <c>spaces: consistent</c> takes the number from the first nested level and then requires it
    ///     for every other level of the document.
    /// </summary>
    [Fact]
    public void IndentationRule_Check_SpacesConsistent_TakesTheFirstNestedLevel()
    {
        // Arrange: a first level indented by three spaces, then a level indented by two and one by four
        var text = Yaml.Lines("a:", "   b: 1", "c:", "  d: 2", "e:", "    f: 3");

        // Act: check with the number taken from the document
        var findings = Check(text);

        // Assert: both later levels are reported against the three spaces of the first
        Assert.Equal("4:3 expected 3 but found 2|6:5 expected 3 but found 4", Describe(findings));
    }

    /// <summary>
    ///     Validates that the number of spaces that <c>consistent</c> found in one document does not leak into
    ///     another check made with the same rule.
    /// </summary>
    [Fact]
    public void IndentationRule_Check_SameRuleTwice_DoesNotShareState()
    {
        // Arrange: a rule that takes the number of spaces from the document, and two documents that disagree
        var rule = CreateRule("consistent", "true", strings: true);
        var threeSpaces = SourceDocument.Create(Yaml.Lines("a:", "   b: 1"));
        var twoSpaces = SourceDocument.Create(Yaml.Lines("a:", "  b: 1"));

        // Act: check the first document, then the second, then the first again
        var first = rule.Check(threeSpaces).ToList();
        var second = rule.Check(twoSpaces).ToList();
        var third = rule.Check(threeSpaces).ToList();

        // Assert: each document is accepted on its own
        Assert.Empty(first);
        Assert.Empty(second);
        Assert.Empty(third);
    }

    /// <summary>
    ///     Validates that every <c>indent-sequences</c> value that a configuration can write is accepted.
    /// </summary>
    [Theory]
    [InlineData("true")]
    [InlineData("false")]
    [InlineData("whatever")]
    [InlineData("consistent")]
    public void IndentationRule_Create_IndentSequencesValue_IsAccepted(string value)
    {
        // Arrange: the value as the configuration loader hands it over
        OptionValue option = value is "true" or "false" ? OptionValue.Boolean(value == "true") : OptionValue.Text(value);

        // Act: create the rule
        var creation = Create(("indent-sequences", option));

        // Assert: a rule and no problems
        Assert.Empty(creation.Problems);
        Assert.IsType<IndentationRule>(creation.Rule);
    }

    /// <summary>
    ///     Validates that the rule has its identifier and accepts no options at all.
    /// </summary>
    [Fact]
    public void IndentationRule_Create_NoOptions_CreatesRuleWithId()
    {
        // Arrange: no options

        // Act: create the rule
        var creation = Create();

        // Assert: a rule with the identifier and no problems
        Assert.Empty(creation.Problems);
        Assert.Equal("indentation", Assert.IsType<IndentationRule>(creation.Rule).Id);
        Assert.Equal("indentation", IndentationRule.Descriptor.Id);
    }

    /// <summary>
    ///     Validates that a value of the wrong kind or range for <c>spaces</c> is reported with the option name.
    /// </summary>
    [Theory]
    [InlineData("boolean")]
    [InlineData("text")]
    [InlineData("quoted")]
    [InlineData("list")]
    [InlineData("zero")]
    [InlineData("negative")]
    public void IndentationRule_Create_SpacesInvalid_ReportsOptionProblem(string kind)
    {
        // Arrange: a value that is neither a whole number of at least 1 nor the word consistent
        OptionValue value = kind switch
        {
            "boolean" => OptionValue.Boolean(true),
            "text" => OptionValue.Text("many"),
            "quoted" => OptionValue.Text("2"),
            "list" => OptionValue.List(["2"]),
            "zero" => OptionValue.Integer(0),
            _ => OptionValue.Integer(-1)
        };

        // Act: create the rule
        var creation = Create(("spaces", value));

        // Assert: no rule, and one problem that names the option and what is accepted
        Assert.Null(creation.Rule);
        var problem = Assert.Single(creation.Problems);
        Assert.Equal("spaces", problem.OptionName);
        Assert.Equal("option \"spaces\" must be a whole number of at least 1 or consistent", problem.Message);
    }

    /// <summary>
    ///     Validates that the smallest and a very large number of spaces are accepted.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(int.MaxValue)]
    public void IndentationRule_Create_SpacesBoundary_IsAccepted(int value)
    {
        // Arrange: a whole number at the lower bound, and one at the largest value

        // Act: create the rule
        var creation = Create(("spaces", OptionValue.Integer(value)));

        // Assert: a rule and no problems
        Assert.Empty(creation.Problems);
        Assert.NotNull(creation.Rule);
    }

    /// <summary>
    ///     Validates that a value of the wrong kind for <c>indent-sequences</c> is reported with the option name.
    /// </summary>
    [Theory]
    [InlineData("integer")]
    [InlineData("text")]
    [InlineData("quoted")]
    [InlineData("list")]
    public void IndentationRule_Create_IndentSequencesInvalid_ReportsOptionProblem(string kind)
    {
        // Arrange: a value that is neither a boolean nor one of the two words
        OptionValue value = kind switch
        {
            "integer" => OptionValue.Integer(1),
            "text" => OptionValue.Text("maybe"),
            "quoted" => OptionValue.Text("true"),
            _ => OptionValue.List(["whatever"])
        };

        // Act: create the rule
        var creation = Create(("indent-sequences", value));

        // Assert: no rule, and one problem that names the option and what is accepted
        Assert.Null(creation.Rule);
        var problem = Assert.Single(creation.Problems);
        Assert.Equal("indent-sequences", problem.OptionName);
        Assert.Equal("option \"indent-sequences\" must be true, false, or one of: whatever, consistent", problem.Message);
    }

    /// <summary>
    ///     Validates that a value that is not a boolean for <c>check-multi-line-strings</c> is reported.
    /// </summary>
    [Theory]
    [InlineData("integer")]
    [InlineData("text")]
    [InlineData("quoted")]
    [InlineData("list")]
    public void IndentationRule_Create_CheckMultiLineStringsInvalid_ReportsOptionProblem(string kind)
    {
        // Arrange: a value that is not true or false
        OptionValue value = kind switch
        {
            "integer" => OptionValue.Integer(1),
            "text" => OptionValue.Text("yes"),
            "quoted" => OptionValue.Text("true"),
            _ => OptionValue.List(["true"])
        };

        // Act: create the rule
        var creation = Create(("check-multi-line-strings", value));

        // Assert: no rule, and one problem that names the option and what is accepted
        Assert.Null(creation.Rule);
        var problem = Assert.Single(creation.Problems);
        Assert.Equal("check-multi-line-strings", problem.OptionName);
        Assert.Equal("option \"check-multi-line-strings\" must be true or false", problem.Message);
    }

    /// <summary>
    ///     Validates that an unknown option is reported together with an invalid one.
    /// </summary>
    [Fact]
    public void IndentationRule_Create_UnknownAndInvalidOptions_AreReportedTogether()
    {
        // Arrange: an unknown option and an invalid value
        var creation = Create(("indent", OptionValue.Integer(2)), ("spaces", OptionValue.Integer(0)));

        // Act and assert: no rule, and both options are named
        Assert.Null(creation.Rule);
        Assert.Equal(["indent", "spaces"], creation.Problems.Select(p => p.OptionName).Order(StringComparer.Ordinal));
        Assert.Contains(
            "the allowed options are: spaces, indent-sequences, check-multi-line-strings",
            creation.Problems.First(p => p.OptionName == "indent").Message);
    }

    /// <summary>
    ///     Validates that carriage return line feed endings give the same findings as line feed endings.
    /// </summary>
    [Fact]
    public void IndentationRule_Check_CrlfAndLf_GiveSameFindings()
    {
        // Arrange: the same lines with both line endings: a mapping, a sequence, a flow collection, and a
        // block scalar without blank lines
        string[] lines =
        [
            "a:", "   b: 1", "  c: 2", "d:", "- e", "f: [", "  1,", "   2", "]", "g: |", "  x", "   y"
        ];

        // Act: check both, including the continuation lines of scalars
        var lf = Check(Yaml.Lines(lines), strings: true);
        var crlf = Check(Yaml.LinesCrlf(lines), strings: true);

        // Assert: the same findings, and there are some
        Assert.Equal(lf, crlf);
        Assert.NotEmpty(lf);
    }

    /// <summary>
    ///     Validates that a blank line inside a scalar does not count as a continuation line, with either line ending.
    /// </summary>
    [Fact]
    public void IndentationRule_Check_BlankLineInScalar_IsNotChecked()
    {
        // Arrange: block, plain, and quoted scalars with a blank line, with both line endings
        string[] lines = ["a: |", "  x", "", "  y", "b: p", "", "   q", "c: \"r", "", "    s\""];

        // Act: check both with the continuation lines checked
        var lf = Check(Yaml.Lines(lines), strings: true);
        var crlf = Check(Yaml.LinesCrlf(lines), strings: true);

        // Assert: nothing is reported for the blank lines, whatever the line ending
        Assert.Empty(lf);
        Assert.Empty(crlf);
    }

    /// <summary>
    ///     Validates that a text without a final line break is checked like one with it.
    /// </summary>
    [Fact]
    public void IndentationRule_Check_NoFinalLineBreak_ReportsLikeWithOne()
    {
        // Arrange: a document without a final line feed, and the same with it
        var without = Yaml.LinesWithoutFinalNewline("a:", "    b:", "      c: 1", "    d: |", "       x");
        var with = without + "\n";

        // Act: check both with the continuation lines checked
        var withoutFindings = Check(without, "2", strings: true);
        var withFindings = Check(with, "2", strings: true);

        // Assert: the same findings
        Assert.Equal(withFindings, withoutFindings);
        Assert.Equal("2:5 expected 2 but found 4|5:8 expected 6 but found 7", Describe(withoutFindings));
    }

    /// <summary>
    ///     Validates that a failure before any token was settled leaves nothing to check and does not throw.
    /// </summary>
    [Theory]
    [InlineData("'x\n")]
    [InlineData("a: [b,\n  'x\n")]
    public void IndentationRule_Check_FailureBeforeContent_ReportsNothing(string text)
    {
        // Arrange: a text on which the scanner fails before it has settled the first tokens
        Assert.NotNull(SourceDocument.Create(text).Tokens.Failure);

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported and nothing is thrown
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a null document is rejected when the rule is called, not when the findings are read.
    /// </summary>
    [Fact]
    public void IndentationRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: a rule with the defaults
        var rule = Create().Rule!;

        // Act and assert: the call throws without enumerating the result
        var exception = Assert.Throws<ArgumentNullException>(() => rule.Check(null!));
        Assert.Equal("document", exception.ParamName);
    }

    /// <summary>
    ///     Validates that the expected indentation of every line is available to callers that need more than the
    ///     findings, with the indentation that the line has.
    /// </summary>
    [Fact]
    public void IndentationRule_GetExpectedIndentation_Document_ListsFoundAndExpectedPerLine()
    {
        // Arrange: a document whose second line is indented too far and whose other lines follow from it
        var rule = CreateRule("2", "true", strings: false);
        var document = SourceDocument.Create(Yaml.Lines("a:", "    b:", "      c: 1", "    d: 2", "e:", "  - 1"));

        // Act: compute the expected indentation
        var lines = rule.GetExpectedIndentation(document);

        // Assert: one entry per line with content, in line order; only the second line differs
        Assert.Equal(
            [
                new IndentationRule.IndentedLine(1, 0, 0, false),
                new IndentationRule.IndentedLine(2, 4, 2, false),
                new IndentationRule.IndentedLine(3, 6, 6, false),
                new IndentationRule.IndentedLine(4, 4, 4, false),
                new IndentationRule.IndentedLine(5, 0, 0, false),
                new IndentationRule.IndentedLine(6, 2, 2, false)
            ],
            lines);
    }

    /// <summary>
    ///     Validates that the continuation lines of scalars are listed, and marked as such, when they are checked.
    /// </summary>
    [Fact]
    public void IndentationRule_GetExpectedIndentation_MultiLineStrings_ListsContinuationLines()
    {
        // Arrange: a literal scalar and a double-quoted scalar that continue on further lines
        var rule = CreateRule("consistent", "true", strings: true);
        var document = SourceDocument.Create(Yaml.Lines("a: |", "  x", "   y", "b: \"p", "  q\""));

        // Act: compute the expected indentation
        var lines = rule.GetExpectedIndentation(document);

        // Assert: the lines that continue a scalar are marked, and the second continuation line differs
        Assert.Equal(
            [
                new IndentationRule.IndentedLine(1, 0, 0, false),
                new IndentationRule.IndentedLine(2, 2, 2, true),
                new IndentationRule.IndentedLine(3, 3, 2, true),
                new IndentationRule.IndentedLine(4, 0, 0, false),
                new IndentationRule.IndentedLine(5, 2, 4, true)
            ],
            lines);
    }

    /// <summary>
    ///     Validates that a line for which no indentation can be right has a negative expected indentation and the
    ///     message of the finding says so.
    /// </summary>
    [Fact]
    public void IndentationRule_GetExpectedIndentation_UnknownIndentation_IsNegative()
    {
        // Arrange: a sequence under a key that is not indented, before any level has shown the number of spaces
        var rule = CreateRule("consistent", "true", strings: false);
        var document = SourceDocument.Create(Yaml.Lines("a:", "- b"));

        // Act: compute the expected indentation
        var lines = rule.GetExpectedIndentation(document);

        // Assert: the second line expects a negative indentation, and its message asks for at least one space more
        Assert.Equal(2, lines.Count);
        Assert.True(lines[1].Expected < 0);
        Assert.Equal("wrong indentation: expected at least 1", lines[1].Message);
    }

    /// <summary>
    ///     Validates that a null document is rejected by the method that computes the expected indentation.
    /// </summary>
    [Fact]
    public void IndentationRule_GetExpectedIndentation_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: a rule with the defaults
        var rule = CreateRule("consistent", "true", strings: false);

        // Act and assert: the call throws
        var exception = Assert.Throws<ArgumentNullException>(() => rule.GetExpectedIndentation(null!));
        Assert.Equal("document", exception.ParamName);
    }

    /// <summary>
    ///     Fixes a text with only the indentation rule enabled, with the given options, and checks that the data is
    ///     unchanged and that fixing again changes nothing.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="spaces">The value of <c>spaces</c>: a whole number or <c>consistent</c>.</param>
    /// <param name="sequences">The value of <c>indent-sequences</c>.</param>
    /// <param name="strings">The value of <c>check-multi-line-strings</c>.</param>
    /// <returns>The fixed file.</returns>
    private static FixedFile FixIndentation(
        string text,
        string spaces = "consistent",
        string sequences = "true",
        bool strings = false) =>
        FixSupport.FixOnly(
            text,
            "indentation",
            ("spaces", int.TryParse(spaces, out var number) ? OptionValue.Integer(number) : OptionValue.Text(spaces)),
            ("indent-sequences", sequences switch
            {
                "true" => OptionValue.Boolean(true),
                "false" => OptionValue.Boolean(false),
                _ => OptionValue.Text(sequences)
            }),
            ("check-multi-line-strings", OptionValue.Boolean(strings)));

    /// <summary>
    ///     Validates that the fix moves a block with the line that moves: the children keep their place relative
    ///     to the parent, and every level gets the number of spaces of the option.
    /// </summary>
    [Theory]
    [InlineData("a:\n  b:\n    c: 1\n    d: 2\n  e: 3\n", "4", "true", "a:\n    b:\n        c: 1\n        d: 2\n    e: 3\n")]
    [InlineData("a:\n    b: 1\nc:\n  d: 2\n", "consistent", "true", "a:\n    b: 1\nc:\n    d: 2\n")]
    [InlineData("a:\n  b: 1\nc:\n    d:\n      e: 2\n", "consistent", "true", "a:\n  b: 1\nc:\n  d:\n    e: 2\n")]
    [InlineData("  a: 1\n  b: 2\n", "consistent", "true", "a: 1\nb: 2\n")]
    [InlineData("a:\n b: 1\n", "2", "true", "a:\n  b: 1\n")]
    [InlineData("a: &x\n    b: 1\n", "2", "true", "a: &x\n  b: 1\n")]
    [InlineData("? a\n:\n    b: 1\n", "2", "true", "? a\n:\n  b: 1\n")]
    public void IndentationRule_Fix_Mappings_ReindentsBlocksConsistently(string text, string spaces, string sequences, string expected)
    {
        // Arrange: block mappings whose levels are indented by another number of spaces than the rule requires

        // Act: fix with only this rule enabled
        var fixedFile = FixIndentation(text, spaces, sequences);

        // Assert: every level has the required indentation, the children moved with their parents, nothing remains
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that the fix indents, un-indents, or accepts the sequences under mapping keys as the option
    ///     <c>indent-sequences</c> says, and moves what is nested in the entries with them.
    /// </summary>
    [Theory]
    [InlineData("a:\n- b\n- c\n", "consistent", "true", "a:\n  - b\n  - c\n")]
    [InlineData("a:\n- b: 1\n  c: 2\nd: 3\n", "4", "true", "a:\n    - b: 1\n      c: 2\nd: 3\n")]
    [InlineData("a:\n  - b\n  - c\nd: 1\n", "2", "false", "a:\n- b\n- c\nd: 1\n")]
    [InlineData("a:\n    - b: 1\n      c: 2\n", "2", "false", "a:\n- b: 1\n  c: 2\n")]
    [InlineData("a:\n  - b\nc:\n- d\n", "consistent", "consistent", "a:\n  - b\nc:\n  - d\n")]
    [InlineData("a:\n- b\nc:\n  - d\n", "consistent", "consistent", "a:\n- b\nc:\n- d\n")]
    [InlineData("a:\n  - b\nc:\n      - d\n", "consistent", "whatever", "a:\n  - b\nc:\n  - d\n")]
    [InlineData("a:\n  - b\nc:\n- d\n", "2", "whatever", "a:\n  - b\nc:\n- d\n")]
    public void IndentationRule_Fix_Sequences_FollowsTheIndentSequencesOption(string text, string spaces, string sequences, string expected)
    {
        // Arrange: sequences under keys in the styles that the option accepts and rejects

        // Act: fix with only this rule enabled
        var fixedFile = FixIndentation(text, spaces, sequences);

        // Assert: the sequences have the style that the option requires, and nothing remains
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
        Assert.All(fixedFile.AppliedFixes, applied => Assert.Equal("indentation", applied.RuleId));
    }

    /// <summary>
    ///     Validates that a sequence that has to be indented gets 2 spaces when the document shows no nested level
    ///     that the number of spaces could be taken from.
    /// </summary>
    [Fact]
    public void IndentationRule_Fix_NoNestedLevelYet_UsesTwoSpaces()
    {
        // Arrange: a document whose only nested level is a sequence that is not indented
        var text = Yaml.Lines("a:", "- b: 1", "  c: 2", "- d");

        // Act: fix with the defaults of the rule, which take the spaces from the document
        var fixedFile = FixIndentation(text);

        // Assert: the sequence is indented by 2 spaces, with what is nested in its entries
        Assert.Equal(Yaml.Lines("a:", "  - b: 1", "    c: 2", "  - d"), fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }
    /// <summary>
    ///     Validates that comments on lines of their own move with the content line that they are indented like,
    ///     so that the fixed point is stable with the rule <c>comments-indentation</c>.
    /// </summary>
    [Theory]
    [InlineData("a:\n    # about b\n    b: 1\n", "a:\n  # about b\n  b: 1\n")]
    [InlineData("a:\n    b: 1\n    # end of a\nc: 2\n", "a:\n  b: 1\n  # end of a\nc: 2\n")]
    [InlineData("a:\n    b: 1\n# about c\nc:\n    d: 2\n", "a:\n  b: 1\n# about c\nc:\n  d: 2\n")]
    [InlineData("a:\n    # first\n    # second\n    b:\n        c: 1\n", "a:\n  # first\n  # second\n  b:\n    c: 1\n")]
    [InlineData("a:\n    b: 1 # inline\n", "a:\n  b: 1 # inline\n")]
    [InlineData("# top\na:\n    b: 1\n", "# top\na:\n  b: 1\n")]
    [InlineData("a:\n    b: 1\n    # last\n", "a:\n  b: 1\n  # last\n")]
    public void IndentationRule_Fix_Comments_MoveWithTheContentTheyAreIndentedLike(string text, string expected)
    {
        // Arrange: comments before, between, and after nested content

        // Act: fix with only this rule enabled
        var fixedFile = FixIndentation(text, "2");

        // Assert: the comments moved with their lines and nothing remains
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that fixing with both comment and indentation rules enabled reaches a text that both accept,
    ///     and that the comments of a misindented text are not moved against each other.
    /// </summary>
    [Fact]
    public void IndentationRule_Fix_WithCommentsIndentation_ReachesAStableText()
    {
        // Arrange: a text with misindented content and misindented comments in several places
        var text = Yaml.Lines(
            "a:",
            "      # before b",
            "    b: 1",
            "       # between",
            "    c:",
            "        - d",
            "     # after d",
            "        - e",
            "# end");
        var settings = FixSupport.Only("indentation", ("spaces", OptionValue.Integer(2)))
            .WithRule("comments-indentation", RuleSettings.Enable(RuleLevel.Error));

        // Act: fix with both rules enabled
        var fixedFile = FixSupport.FixChecked(text, settings);

        // Assert: both rules accept the result, which keeps the comments with the content they are close to
        Assert.Empty(fixedFile.RemainingProblems);
        Assert.Equal(
            Yaml.Lines(
                "a:",
                "  # before b",
                "  b: 1",
                "  # between",
                "  c:",
                "    - d",
                "    # after d",
                "    - e",
                "# end"),
            fixedFile.FixedText);
    }

    /// <summary>
    ///     Validates that the lines of a scalar that continues on further lines, and a block scalar, move with
    ///     their parent and keep their relative indentation.
    /// </summary>
    [Theory]
    [InlineData("a:\n    b: |\n        x\n          y\n    c: 1\n", "a:\n  b: |\n      x\n        y\n  c: 1\n")]
    [InlineData("a:\n    b: >\n        x\n\n        y\n    c: 1\n", "a:\n  b: >\n      x\n\n      y\n  c: 1\n")]
    [InlineData("a:\n    b: |+\n        x\n          \n    c: 1\n", "a:\n  b: |+\n      x\n        \n  c: 1\n")]
    [InlineData("a:\n    b: |2\n          x\n    c: 1\n", "a:\n  b: |2\n        x\n  c: 1\n")]
    [InlineData("a:\n    b: one\n       two\n    c: 1\n", "a:\n  b: one\n     two\n  c: 1\n")]
    [InlineData("a:\n    b: \"one\n       two\"\n    c: 1\n", "a:\n  b: \"one\n     two\"\n  c: 1\n")]
    [InlineData("a:\n    b: [1,\n       2]\n    c: 1\n", "a:\n  b: [1,\n      2]\n  c: 1\n")]
    [InlineData("a:\n    b: {x: 1,\n         y: 2\n    }\n", "a:\n  b: {x: 1,\n      y: 2\n  }\n")]
    public void IndentationRule_Fix_MultiLineScalarsAndFlows_MoveWithTheirParent(string text, string expected)
    {
        // Arrange: block scalars, multi-line scalars, and flow collections that span lines under a misindented key

        // Act: fix with only this rule enabled
        var fixedFile = FixIndentation(text, "2");

        // Assert: the lines moved by the same number of characters as the key, so the data is unchanged
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
        Assert.NotEmpty(fixedFile.AppliedFixes);
    }

    /// <summary>
    ///     Validates that, with <c>check-multi-line-strings</c>, a block scalar moves as a whole to where the check
    ///     expects its first line, that the continuation lines of other scalars are aligned, and that a line of a
    ///     block scalar that is indented differently from the first one stays reported.
    /// </summary>
    [Fact]
    public void IndentationRule_Fix_CheckMultiLineStrings_AlignsScalarsAndKeepsBlockScalarContent()
    {
        // Arrange: a block scalar, a plain scalar, and a quoted scalar that are not indented as the check expects
        var text = Yaml.Lines("a:", "  b: |", "        x", "          y", "  c: one", "   two", "  d: \"q", "    r\"");

        // Act: fix with the check of multi-line strings
        var fixedFile = FixIndentation(text, "2", strings: true);

        // Assert: the block scalar moved as a whole, so the more indented line stays reported, the others are aligned
        Assert.Empty(fixedFile.RefusedFixes);
        Assert.Equal(Yaml.Lines("a:", "  b: |", "    x", "      y", "  c: one", "     two", "  d: \"q", "      r\""), fixedFile.FixedText);
        var problem = Assert.Single(fixedFile.RemainingProblems);
        Assert.Equal(4, problem.Line);
        Assert.False(problem.Fixable);
    }

    /// <summary>
    ///     Validates that the fix gives the same result for carriage return line feed endings, keeps them, and
    ///     fixes every document of a stream.
    /// </summary>
    [Fact]
    public void IndentationRule_Fix_CrlfAndSeveralDocuments_KeepsEndingsAndFixesEachDocument()
    {
        // Arrange: three documents, the first of which is indented with four spaces, with carriage returns
        var text = Yaml.LinesCrlf("a:", "    b: 1", "---", "c:", "  d:", "      - e", "...", "---", "f: 1");

        // Act: fix with the spaces that the first document shows
        var fixedFile = FixIndentation(text);

        // Assert: every document uses the number of spaces of the first one, and the endings are untouched
        Assert.Equal(Yaml.LinesCrlf("a:", "    b: 1", "---", "c:", "    d:", "        - e", "...", "---", "f: 1"), fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that text that is already indented as required, empty text, text that the rule is disabled
    ///     for by a directive, and text with a syntax error are not changed.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("a:\n  b: 1\n  c:\n    - d\n")]
    [InlineData("# only a comment\n")]
    [InlineData("# yamllint disable rule:indentation\na:\n    b: 1\nc:\n  d: 1\n")]
    [InlineData("a:\n    b: 1\nc: [1\n")]
    [InlineData("a:\n    b: 1\n  c: 2\n")]
    public void IndentationRule_Fix_CleanDisabledOrBrokenText_IsNotChanged(string text)
    {
        // Arrange: text that has nothing to fix or must not be fixed

        // Act: fix with only this rule enabled
        var fixedFile = FixIndentation(text);

        // Assert: the text is the same
        Assert.Equal(text, fixedFile.FixedText);
        Assert.Empty(fixedFile.AppliedFixes);
    }

    /// <summary>
    ///     Validates the contract of a fixable rule: layout phase, no relaxation, the fixability partial, and null
    ///     arguments rejected.
    /// </summary>
    [Fact]
    public void IndentationRule_Analyze_Contract_PhaseRelaxationAndNullArguments()
    {
        // Arrange: the rule and a document
        var rule = RuleFixing.Create(IndentationRule.Descriptor);
        var document = SourceDocument.Create("a: 1\n");

        // Act and assert: phase, relaxation, fixability, and the named null arguments
        Assert.Equal(FixPhase.Layout, rule.Phase);
        Assert.Equal(DataRelaxation.None, rule.Relaxation);
        Assert.Equal(RuleFixability.Partial, IndentationRule.Descriptor.Fixability);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Analyze(null!, FixContext.Default)).ParamName);
        Assert.Equal("context", Assert.Throws<ArgumentNullException>(() => rule.Analyze(document, null!)).ParamName);
    }

    /// <summary>
    ///     Validates that the fixes are the findings of the check, one for each, that the edits of a block belong
    ///     to the finding that moves it, and that a finding that cannot be fixed has no edits.
    /// </summary>
    [Fact]
    public void IndentationRule_Analyze_Findings_AreFixedByTheEditsOfTheirBlock()
    {
        // Arrange: a misindented block whose child is not reported itself
        var text = Yaml.Lines("a:", "    b:", "      c: 1", "      d: 2", "e: 3");

        // Act: analyze with the number of spaces 2 (the helper also compares with Check)
        var fixes = RuleFixing.Analyze(IndentationRule.Descriptor, text, RuleFixing.Int("spaces", 2));

        // Assert: one fix for the finding, whose edits move the three lines of the block
        var fix = Assert.Single(fixes);
        Assert.Equal(2, fix.Finding.Line);
        Assert.Equal(3, fix.Edits.Count);
        Assert.Equal(Yaml.Lines("a:", "  b:", "    c: 1", "    d: 2", "e: 3"), RuleFixing.Apply(text, fixes));
    }

    /// <summary>
    ///     Validates that a line of a block scalar that is indented differently from the first line of the scalar
    ///     is reported with the check of multi-line strings and has no fix.
    /// </summary>
    [Fact]
    public void IndentationRule_Analyze_BlockScalarLineOfOtherIndentation_HasNoFix()
    {
        // Arrange: a block scalar whose second line is indented deeper than its first
        var text = Yaml.Lines("a:", "  b: |", "    x", "      y");

        // Act: analyze with the check of multi-line strings
        var fixes = RuleFixing.Analyze(
            IndentationRule.Descriptor,
            text,
            RuleFixing.Int("spaces", 2),
            RuleFixing.Bool("check-multi-line-strings", true));

        // Assert: the line is reported and cannot be fixed, because its relative indentation is data
        var fix = Assert.Single(fixes);
        Assert.Equal(4, fix.Finding.Line);
        Assert.False(fix.IsFixable);
    }

    /// <summary>
    ///     Validates that a text that has no finding has no fix.
    /// </summary>
    [Fact]
    public void IndentationRule_Analyze_CleanText_ReturnsNoFixes()
    {
        // Arrange: a text that is indented as required

        // Act: analyze
        var fixes = RuleFixing.Analyze(IndentationRule.Descriptor, Yaml.Lines("a:", "  - b", "  - c"));

        // Assert: nothing to fix
        Assert.Empty(fixes);
    }
}


