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
///     Unit tests for <see cref="EmptyValuesRule"/>.
/// </summary>
/// <remarks>
///     The expected findings are the output of yamllint 1.38 for the same texts. Documents are built from lines
///     where line endings and a missing final line feed matter. Directive comments are applied by the linting
///     engine, not by the rule; the engine tests cover them.
/// </remarks>
public class EmptyValuesRuleTests
{
    /// <summary>
    ///     The message for an empty value in a block mapping.
    /// </summary>
    private const string BlockMapping = "empty value in block mapping";

    /// <summary>
    ///     The message for an empty value in a flow mapping.
    /// </summary>
    private const string FlowMapping = "empty value in flow mapping";

    /// <summary>
    ///     The message for an empty entry of a block sequence.
    /// </summary>
    private const string BlockSequence = "empty value in block sequence";

    /// <summary>
    ///     The names of the three options.
    /// </summary>
    private static readonly string[] OptionNames = ["forbid-in-block-mappings", "forbid-in-flow-mappings", "forbid-in-block-sequences"];

    /// <summary>
    ///     Creates the rule from the given options.
    /// </summary>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The creation result.</returns>
    private static RuleCreation Create(params (string Name, OptionValue Value)[] options) =>
        EmptyValuesRule.Descriptor.Create(options.ToDictionary(o => o.Name, o => o.Value));

    /// <summary>
    ///     Creates the rule with the given options switched off and the others at their default.
    /// </summary>
    /// <param name="off">The names of the options that are set to <see langword="false"/>.</param>
    /// <returns>The rule.</returns>
    private static EmptyValuesRule CreateRule(params string[] off) =>
        Assert.IsType<EmptyValuesRule>(Create([.. off.Select(name => (name, OptionValue.Boolean(false)))]).Rule);

    /// <summary>
    ///     Checks a text with a rule that has the given options switched off.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="off">The names of the options that are set to <see langword="false"/>.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string text, params string[] off) =>
        [.. CreateRule(off).Check(SourceDocument.Create(text))];

    /// <summary>
    ///     Applies the edits of a rule to a text, from the last edit to the first.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="edits">The edits, in document order.</param>
    /// <returns>The edited text.</returns>
    private static string Apply(string text, IEnumerable<ValueEdit> edits) =>
        edits.Reverse().Aggregate(text, (current, edit) => current[..edit.StartIndex] + edit.Replacement + current[edit.EndIndex..]);

    /// <summary>
    ///     Validates that a key with nothing after its colon is reported at the column just after the colon, whether
    ///     the next key or the end of the mapping follows.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Check_BlockMappingValue_ReportsAfterColon()
    {
        // Arrange: empty values that are followed by a key of the same mapping, and by the end of a nested mapping
        // and of the document
        var text = Yaml.Lines("a:", "b: 1", "c:", "  d:", "  e: 2", "f:");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: each empty value is reported on its own line, after its colon
        Assert.Equal(
            [new RuleFinding(1, 3, BlockMapping), new RuleFinding(4, 5, BlockMapping), new RuleFinding(6, 3, BlockMapping)],
            findings);
    }

    /// <summary>
    ///     Validates that a value with content, a null spelled out, an anchor, or a tag is not empty.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Check_ValueWithContent_ReportsNothing()
    {
        // Arrange: values with content of every kind, including an indented block and an indentless sequence
        var text = Yaml.Lines(
            "a: null",
            "b: ~",
            "c: ''",
            "d: &x",
            "e: !!null",
            "f: !!str",
            "g:",
            "  h: 1",
            "i:",
            "- j",
            "k: |",
            "  x",
            "l: 1");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a hyphen with nothing after it is reported at the column just after the hyphen, whether
    ///     another hyphen, a key, or the end of the sequence follows.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Check_BlockSequenceEntry_ReportsAfterHyphen()
    {
        // Arrange: empty entries that are followed by an entry, and by the end of a nested sequence and of the document
        var text = Yaml.Lines("-", "- a", "-", "---", "k:", "  -", "  - b", "m: 1", "---", "- c", "-");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: each empty entry is reported on its own line, after its hyphen
        Assert.Equal(
            [
                new RuleFinding(1, 2, BlockSequence),
                new RuleFinding(3, 2, BlockSequence),
                new RuleFinding(6, 4, BlockSequence),
                new RuleFinding(11, 2, BlockSequence)
            ],
            findings);
    }

    /// <summary>
    ///     Validates that a value of a flow mapping with nothing after its colon is reported at the column just
    ///     after the colon, also when the colon is directly before the closing brace.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Check_FlowMappingValue_ReportsAfterColon()
    {
        // Arrange: empty values followed by a comma, by spaces and a brace, and directly by a brace, in documents
        // of their own
        var text = Yaml.Lines("{a: , b: 1}", "---", "{c: 1, d:}", "---", "{e:, f: }", "---", "{g:}");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: each empty value is reported after its colon
        Assert.Equal(
            [
                new RuleFinding(1, 4, FlowMapping),
                new RuleFinding(3, 10, FlowMapping),
                new RuleFinding(5, 4, FlowMapping),
                new RuleFinding(5, 8, FlowMapping),
                new RuleFinding(7, 4, FlowMapping)
            ],
            findings);
    }

    /// <summary>
    ///     Validates that the pair of a flow sequence and a mapping nested in another flow mapping are checked, and
    ///     that a pair at the end of a flow sequence is not reported.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Check_NestedFlowCollections_ChecksEveryMapping()
    {
        // Arrange: a flow mapping with a pair in a flow sequence and a nested mapping, and a sequence with a pair at
        // its end
        var text = Yaml.Lines("{a: [b: , c], d: {e:}}", "---", "[x: ]", "---", "[y:]", "---", "{k: [1, 2], l: {m: 3}}");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the pair of the sequence that a comma follows, and the nested empty value, are reported
        Assert.Equal([new RuleFinding(1, 8, FlowMapping), new RuleFinding(1, 21, FlowMapping)], findings);
    }

    /// <summary>
    ///     Validates that an explicit key and an explicit value are checked like a simple key.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Check_ExplicitKeys_AreChecked()
    {
        // Arrange: explicit keys, one with an empty value, one without a value, and one with an empty value last
        var text = Yaml.Lines("? a", ":", "? b", "? c", ": 1", "? d", ":");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: only the explicit values that have no content are reported
        Assert.Equal([new RuleFinding(2, 2, BlockMapping), new RuleFinding(7, 2, BlockMapping)], findings);
    }

    /// <summary>
    ///     Validates that each option switches off its own check and leaves the others on.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Check_Options_SwitchOffEachCheck()
    {
        // Arrange: one empty value of each kind, in documents of their own
        var text = Yaml.Lines("a:", "---", "{b: }", "---", "-");

        // Act: check with each option switched off in turn, and with all switched off
        var noBlockMappings = Check(text, "forbid-in-block-mappings");
        var noFlowMappings = Check(text, "forbid-in-flow-mappings");
        var noBlockSequences = Check(text, "forbid-in-block-sequences");
        var none = Check(text, OptionNames);

        // Assert: each option removes the findings of its own kind only
        Assert.Equal([new RuleFinding(3, 4, FlowMapping), new RuleFinding(5, 2, BlockSequence)], noBlockMappings);
        Assert.Equal([new RuleFinding(1, 3, BlockMapping), new RuleFinding(5, 2, BlockSequence)], noFlowMappings);
        Assert.Equal([new RuleFinding(1, 3, BlockMapping), new RuleFinding(3, 4, FlowMapping)], noBlockSequences);
        Assert.Empty(none);
    }

    /// <summary>
    ///     Validates that comments are not content: an empty value that is followed by a comment is reported, and
    ///     a comment that looks like a value does not hide it.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Check_Comments_AreNotContent()
    {
        // Arrange: empty values with comments after them, and a value that is an indented block after a comment
        var empty = Yaml.Lines("a: # comment", "b: 1", "---", "- # d", "- x # e");
        var block = Yaml.Lines("b: # c", "  c: 1");

        // Act: check both with the defaults
        var findings = Check(empty);
        var nested = Check(block);

        // Assert: the empty value of each comment line is reported, and a value that has an indented block is not
        Assert.Equal([new RuleFinding(1, 3, BlockMapping), new RuleFinding(4, 2, BlockSequence)], findings);
        Assert.Empty(nested);
    }

    /// <summary>
    ///     Validates that a colon or hyphen inside a scalar is not an indicator.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Check_IndicatorsInScalars_ReportNothing()
    {
        // Arrange: scalars that contain colons and hyphens
        var text = Yaml.Lines("a: b:c", "d: 'e:'", "f: \"-\"", "g: -", "h: x-", "i: |", "  j:", "  -");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that carriage return line feed endings give the same findings as line feed endings.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Check_CrlfAndLf_GiveSameFindings()
    {
        // Arrange: the same lines with both endings
        string[] lines = ["a:", "b:", "  - 1", "  -"];

        // Act: check both
        var lf = Check(Yaml.Lines(lines));
        var crlf = Check(Yaml.LinesCrlf(lines));

        // Assert: the findings are the same
        Assert.Equal([new RuleFinding(1, 3, BlockMapping), new RuleFinding(4, 4, BlockSequence)], lf);
        Assert.Equal(lf, crlf);
    }

    /// <summary>
    ///     Validates that a text without a final line break is checked like one with it.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Check_NoFinalLineBreak_ReportsLikeWithOne()
    {
        // Arrange: an empty value at the very end of the text
        var with = Yaml.Lines("a: 1", "b:");
        var without = Yaml.LinesWithoutFinalNewline("a: 1", "b:");

        // Act: check both
        var withFindings = Check(with);
        var withoutFindings = Check(without);

        // Assert: the same finding
        Assert.Equal([new RuleFinding(2, 3, BlockMapping)], withFindings);
        Assert.Equal(withFindings, withoutFindings);
    }

    /// <summary>
    ///     Validates that the columns count code points, so that characters outside the Basic Multilingual Plane
    ///     do not shift a finding.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Check_AstralCharacterBefore_ReportsCodePointColumn()
    {
        // Arrange: an emoji as the key of an empty value, in a block and in a flow mapping
        var text = Yaml.Lines("\U0001F600:", "---", "{\U0001F600: }");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the column counts the emoji once
        Assert.Equal([new RuleFinding(1, 3, BlockMapping), new RuleFinding(3, 4, FlowMapping)], findings);
    }

    /// <summary>
    ///     Validates that every document of a text with several documents is checked.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Check_SeveralDocuments_ChecksEachOne()
    {
        // Arrange: three documents, the last after an end marker
        var text = Yaml.Lines("---", "a:", "---", "- b", "-", "...", "---", "{c: }");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding per document
        Assert.Equal(
            [new RuleFinding(2, 3, BlockMapping), new RuleFinding(5, 2, BlockSequence), new RuleFinding(8, 4, FlowMapping)],
            findings);
    }

    /// <summary>
    ///     Validates that an empty text, and a text with only comments, has nothing to report.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("\n")]
    [InlineData("# a:\n")]
    [InlineData("---\n")]
    [InlineData("---\n...\n")]
    public void EmptyValuesRule_Check_NoContent_ReportsNothing(string text)
    {
        // Arrange: a text without any entry

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a syntax error does not stop the rule from checking the text before the error.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError()
    {
        // Arrange: a first line with an empty value, and a quoted scalar that is never closed
        var text = Yaml.Lines("a:", "b: 1", "c: 'x");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the finding before the error is reported
        Assert.Equal([new RuleFinding(1, 3, BlockMapping)], findings);
    }

    /// <summary>
    ///     Validates that a failure before any token was settled leaves nothing to check and does not throw.
    /// </summary>
    [Theory]
    [InlineData("'x\n")]
    [InlineData("{a: , 'x\n")]
    public void EmptyValuesRule_Check_FailureBeforeContent_ReportsNothing(string text)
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
    public void EmptyValuesRule_Create_NoOptions_CreatesRuleWithId()
    {
        // Arrange: no options

        // Act: create the rule
        var creation = Create();

        // Assert: a rule with the identifier and no problems
        Assert.Empty(creation.Problems);
        Assert.Equal("empty-values", Assert.IsType<EmptyValuesRule>(creation.Rule).Id);
        Assert.Equal("empty-values", EmptyValuesRule.Descriptor.Id);
    }

    /// <summary>
    ///     Validates that, by default, empty values are forbidden in block mappings, flow mappings, and block
    ///     sequences.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Check_NoOptions_ForbidsAllThreeKinds()
    {
        // Arrange: one empty value of each kind
        var text = Yaml.Lines("a:", "---", "{b: }", "---", "-");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: all three are reported
        Assert.Equal(
            [new RuleFinding(1, 3, BlockMapping), new RuleFinding(3, 4, FlowMapping), new RuleFinding(5, 2, BlockSequence)],
            findings);
    }

    /// <summary>
    ///     Validates that a value that is not a boolean is reported with the option name and that no rule is created.
    /// </summary>
    /// <param name="option">The option name.</param>
    /// <param name="kind">The kind of the invalid value.</param>
    [Theory]
    [InlineData("forbid-in-block-mappings", "integer")]
    [InlineData("forbid-in-block-mappings", "text")]
    [InlineData("forbid-in-block-mappings", "quoted")]
    [InlineData("forbid-in-block-mappings", "list")]
    [InlineData("forbid-in-flow-mappings", "integer")]
    [InlineData("forbid-in-flow-mappings", "text")]
    [InlineData("forbid-in-flow-mappings", "quoted")]
    [InlineData("forbid-in-flow-mappings", "list")]
    [InlineData("forbid-in-block-sequences", "integer")]
    [InlineData("forbid-in-block-sequences", "text")]
    [InlineData("forbid-in-block-sequences", "quoted")]
    [InlineData("forbid-in-block-sequences", "list")]
    public void EmptyValuesRule_Create_OptionOfWrongKind_ReportsOptionProblem(string option, string kind)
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
        var creation = Create((option, value));

        // Assert: no rule, and one problem that names the option and what is accepted
        Assert.Null(creation.Rule);
        var problem = Assert.Single(creation.Problems);
        Assert.Equal(option, problem.OptionName);
        Assert.Equal($"option \"{option}\" must be true or false", problem.Message);
    }

    /// <summary>
    ///     Validates that an unknown option is reported together with an invalid one.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Create_UnknownAndInvalidOptions_AreReportedTogether()
    {
        // Arrange: an unknown option and an invalid value
        var creation = Create(("forbid-empty", OptionValue.Boolean(true)), ("forbid-in-flow-mappings", OptionValue.Integer(1)));

        // Act and assert: no rule, and both options are named
        Assert.Null(creation.Rule);
        Assert.Equal(["forbid-empty", "forbid-in-flow-mappings"], creation.Problems.Select(p => p.OptionName).Order(StringComparer.Ordinal));
        Assert.Contains(
            "the allowed options are: forbid-in-block-mappings, forbid-in-flow-mappings, forbid-in-block-sequences",
            creation.Problems.First(p => p.OptionName == "forbid-empty").Message);
    }

    /// <summary>
    ///     Validates that a null document is rejected when the rule is called, not when the findings are read.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: a rule with the defaults
        var rule = CreateRule();

        // Act and assert: both calls throw without enumerating the result
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Check(null!)).ParamName);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.FindValues(null!)).ParamName);
    }

    /// <summary>
    ///     Validates that each finding has the empty span just after its colon or hyphen and the text that a fix
    ///     inserts there.
    /// </summary>
    [Theory]
    [InlineData("a:\nb: 1\n", 2)]
    [InlineData("a: \nb: 1\n", 2)]
    [InlineData("a: # c\nb: 1\n", 2)]
    [InlineData("-\n- a\n", 1)]
    [InlineData("- # c\n- a\n", 1)]
    [InlineData("{a: , b: 1}\n", 3)]
    [InlineData("{c: 1, d:}\n", 9)]
    [InlineData("{e:}\n", 3)]
    [InlineData("k:\n  -\n  - b\n", 6)]
    public void EmptyValuesRule_Analyze_Finding_InsertsNullAfterIndicator(string text, int offset)
    {
        // Arrange: a document with one empty value

        // Act: analyze with the defaults
        var findings = CreateRule().FindValues(SourceDocument.Create(text)).ToList();

        // Assert: the edit inserts a space and the word null just after the colon or hyphen
        Assert.Equal(new ValueEdit(offset, offset, " null"), Assert.Single(findings).Edit);
    }

    /// <summary>
    ///     Validates that the findings of the analysis are those of the check, and that applying all edits leaves a
    ///     text without a finding.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Analyze_ApplyingEdits_LeavesNoFinding()
    {
        // Arrange: a document with empty values of every kind, with spaces and comments after them
        var text = Yaml.Lines("a: # c", "b:", "  - ", "  -", "  - x", "c: {d: , e:, f: 1}", "g:");
        var rule = CreateRule();
        var document = SourceDocument.Create(text);

        // Act: analyze, apply the edits, and check the edited text
        var findings = rule.FindValues(document).ToList();
        var edited = Apply(text, findings.Select(f => f.Edit!.Value));
        var remaining = rule.Check(SourceDocument.Create(edited)).ToList();

        // Assert: the analysis reports the findings of the check, and the edited text has none and keeps the comment
        Assert.Equal(rule.Check(document), findings.Select(f => f.Finding));
        Assert.Equal(6, findings.Count);
        Assert.Empty(remaining);
        Assert.Contains("a: null # c", edited, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the fix writes an explicit null after the colon or the hyphen of an empty value and keeps
    ///     the comment and everything else.
    /// </summary>
    [Theory]
    [InlineData("a:\n", "a: null\n")]
    [InlineData("a: # c\nb: 1\n", "a: null # c\nb: 1\n")]
    [InlineData("a:\nb:\n", "a: null\nb: null\n")]
    [InlineData("a:", "a: null")]
    [InlineData("-\n- b\n", "- null\n- b\n")]
    [InlineData("- # c\n- b\n", "- null # c\n- b\n")]
    [InlineData("a:\n  -\n  - x\n", "a:\n  - null\n  - x\n")]
    [InlineData("{a: , b: 1}\n", "{a: null , b: 1}\n")]
    [InlineData("{a:, b: 1}\n", "{a: null, b: 1}\n")]
    [InlineData("{a: }\n", "{a: null }\n")]
    [InlineData("{a: 1, b: }\n", "{a: 1, b: null }\n")]
    [InlineData("a:\r\nb:\r\n", "a: null\r\nb: null\r\n")]
    [InlineData("a:\n---\nb:\n", "a: null\n---\nb: null\n")]
    [InlineData("a: ~\nb: null\nc: !!null\nd: &x\ne:\n  f: 1\ng: ''\nh: |\n  x\n# a:\n", "a: ~\nb: null\nc: !!null\nd: &x\ne:\n  f: 1\ng: ''\nh: |\n  x\n# a:\n")]
    [InlineData("a: [\n", "a: [\n")]
    [InlineData("", "")]
    public void EmptyValuesRule_Fix_EmptyValues_BecomeExplicitNulls(string text, string expected)
    {
        // Arrange: empty values in block and flow mappings and in block sequences, with comments and several documents

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(text, "empty-values");

        // Assert: the nulls are written, nothing else changed, and nothing was refused
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RefusedFixes);
    }

    /// <summary>
    ///     Validates that each option switches off the fix of its place.
    /// </summary>
    [Theory]
    [InlineData(false, true, true, "a:\nb: [x]\nc: {d: null }\ne:\n  - null\n")]
    [InlineData(true, false, true, "a: null\nb: [x]\nc: {d: }\ne:\n  - null\n")]
    [InlineData(true, true, false, "a: null\nb: [x]\nc: {d: null }\ne:\n  -\n")]
    public void EmptyValuesRule_Fix_Options_AreHonored(bool blockMappings, bool flowMappings, bool blockSequences, string expected)
    {
        // Arrange: one empty value of each place
        const string text = "a:\nb: [x]\nc: {d: }\ne:\n  -\n";

        // Act: fix with the options
        var fixedFile = FixSupport.FixOnly(
            text,
            "empty-values",
            RuleFixing.Bool("forbid-in-block-mappings", blockMappings),
            RuleFixing.Bool("forbid-in-flow-mappings", flowMappings),
            RuleFixing.Bool("forbid-in-block-sequences", blockSequences));

        // Assert: only the forbidden places are filled
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that the empty value of <c>{key:}</c> is reported but not fixed, because the scanner reads the
    ///     colon as a part of the key.
    /// </summary>
    [Theory]
    [InlineData("{a:}\n")]
    [InlineData("{a: 1, b:}\n")]
    public void EmptyValuesRule_Fix_ColonAtTheEndOfAFlowMapping_StaysAsAProblem(string text)
    {
        // Arrange: a flow mapping whose last key has no space before the closing brace

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(text, "empty-values");

        // Assert: the text is unchanged and the problem is not fixable
        Assert.Equal(text, fixedFile.FixedText);
        var problem = Assert.Single(fixedFile.RemainingProblems);
        Assert.False(problem.Fixable);
    }

    /// <summary>
    ///     Validates the contract of the rule as a fixable rule.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Analyze_Contract_PartialFixabilityContentPhaseAndNoRelaxation()
    {
        // Arrange: the rule created with the defaults
        var rule = RuleFixing.Create(EmptyValuesRule.Descriptor);

        // Act and assert: the catalog and the rule agree, and the arguments are validated
        Assert.Equal(RuleFixability.Partial, RuleCatalog.GetFixability("empty-values"));
        Assert.Equal(FixPhase.Content, rule.Phase);
        Assert.Equal(DataRelaxation.None, rule.Relaxation);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Analyze(null!, FixContext.Default)).ParamName);
        Assert.Equal("context", Assert.Throws<ArgumentNullException>(() => rule.Analyze(SourceDocument.Create("a: 1\n"), null!)).ParamName);
    }

    /// <summary>
    ///     Validates that the fix of a finding inserts the null just after the indicator.
    /// </summary>
    [Fact]
    public void EmptyValuesRule_Analyze_Finding_HasTheInsertionOfTheNullAsItsEdit()
    {
        // Arrange: one empty value

        // Act: analyze with the defaults
        var fix = Assert.Single(RuleFixing.Analyze(EmptyValuesRule.Descriptor, "a:\n"));

        // Assert: one insertion after the colon
        Assert.Equal([TextEdit.Insert(2, " null")], fix.Edits);
    }
}
