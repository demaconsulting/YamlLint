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
///     Unit tests for <see cref="OctalValuesRule"/>.
/// </summary>
/// <remarks>
///     The expected findings are the output of yamllint 1.38 for the same texts. Documents are built from lines
///     where line endings and a missing final line feed matter. Directive comments are applied by the linting
///     engine, not by the rule; the engine tests cover them.
/// </remarks>
public class OctalValuesRuleTests
{
    /// <summary>
    ///     Builds the message of an implicit octal finding.
    /// </summary>
    /// <param name="value">The number as written.</param>
    /// <returns>The message.</returns>
    private static string Implicit(string value) => $"forbidden implicit octal value \"{value}\"";

    /// <summary>
    ///     Builds the message of an explicit octal finding.
    /// </summary>
    /// <param name="value">The number as written.</param>
    /// <returns>The message.</returns>
    private static string Explicit(string value) => $"forbidden explicit octal value \"{value}\"";

    /// <summary>
    ///     Creates the rule from the given options.
    /// </summary>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The creation result.</returns>
    private static RuleCreation Create(params (string Name, OptionValue Value)[] options) =>
        OctalValuesRule.Descriptor.Create(options.ToDictionary(o => o.Name, o => o.Value));

    /// <summary>
    ///     Creates the rule with the given options.
    /// </summary>
    /// <param name="forbidImplicit">The value of <c>forbid-implicit-octal</c>, or <see langword="null"/> for the default.</param>
    /// <param name="forbidExplicit">The value of <c>forbid-explicit-octal</c>, or <see langword="null"/> for the default.</param>
    /// <returns>The rule.</returns>
    private static OctalValuesRule CreateRule(bool? forbidImplicit = null, bool? forbidExplicit = null)
    {
        var options = new List<(string, OptionValue)>();
        if (forbidImplicit is not null)
        {
            options.Add(("forbid-implicit-octal", OptionValue.Boolean(forbidImplicit.Value)));
        }

        if (forbidExplicit is not null)
        {
            options.Add(("forbid-explicit-octal", OptionValue.Boolean(forbidExplicit.Value)));
        }

        return Assert.IsType<OctalValuesRule>(Create([.. options]).Rule);
    }

    /// <summary>
    ///     Checks a text with a rule created with the given options.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="forbidImplicit">The value of <c>forbid-implicit-octal</c>, or <see langword="null"/> for the default.</param>
    /// <param name="forbidExplicit">The value of <c>forbid-explicit-octal</c>, or <see langword="null"/> for the default.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string text, bool? forbidImplicit = null, bool? forbidExplicit = null) =>
        [.. CreateRule(forbidImplicit, forbidExplicit).Check(SourceDocument.Create(text))];

    /// <summary>
    ///     Applies the edits of a rule to a text, from the last edit to the first.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="edits">The edits, in document order and without overlap.</param>
    /// <returns>The edited text.</returns>
    private static string Apply(string text, IEnumerable<ValueEdit> edits) =>
        edits.Reverse().Aggregate(text, (current, edit) => current[..edit.StartIndex] + edit.Replacement + current[edit.EndIndex..]);

    /// <summary>
    ///     Validates that a zero followed by octal digits is reported, at the column just after the number.
    /// </summary>
    /// <param name="value">The number.</param>
    [Theory]
    [InlineData("010")]
    [InlineData("00")]
    [InlineData("0777")]
    [InlineData("01234567")]
    [InlineData("0000")]
    public void OctalValuesRule_Check_ImplicitOctal_ReportsAtEndOfNumber(string value)
    {
        // Arrange: a value that starts with zero and has only the digits 0 to 7
        var text = Yaml.Lines("a: " + value);

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding at the column just after the last digit
        Assert.Equal([new RuleFinding(1, 4 + value.Length, Implicit(value))], findings);
    }

    /// <summary>
    ///     Validates that 0o followed by octal digits is reported, at the column just after the number.
    /// </summary>
    /// <param name="value">The number.</param>
    [Theory]
    [InlineData("0o10")]
    [InlineData("0o7")]
    [InlineData("0o0")]
    [InlineData("0o01234567")]
    public void OctalValuesRule_Check_ExplicitOctal_ReportsAtEndOfNumber(string value)
    {
        // Arrange: a value that starts with 0o and has only the digits 0 to 7
        var text = Yaml.Lines("a: " + value);

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding at the column just after the last digit
        Assert.Equal([new RuleFinding(1, 4 + value.Length, Explicit(value))], findings);
    }

    /// <summary>
    ///     Validates that numbers and text that are not octal in the sense of the rule are not reported.
    /// </summary>
    /// <param name="value">The value.</param>
    [Theory]
    [InlineData("0")]
    [InlineData("7")]
    [InlineData("10")]
    [InlineData("08")]
    [InlineData("09")]
    [InlineData("0789")]
    [InlineData("0_7")]
    [InlineData("+010")]
    [InlineData("-010")]
    [InlineData("07.5")]
    [InlineData("0o")]
    [InlineData("0o8")]
    [InlineData("0O10")]
    [InlineData("0o10_0")]
    [InlineData("-0o10")]
    [InlineData("0x10")]
    [InlineData("0b1")]
    [InlineData("010,021")]
    [InlineData("07 07")]
    [InlineData("x010")]
    public void OctalValuesRule_Check_OtherNumbers_ReportsNothing(string value)
    {
        // Arrange: a value that the rule does not report
        var text = Yaml.Lines("a: " + value);

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that quoted scalars and block scalars are text and are not checked.
    /// </summary>
    [Fact]
    public void OctalValuesRule_Check_QuotedAndBlockScalars_ReportsNothing()
    {
        // Arrange: quoted numbers, and numbers as the lines of block scalars
        var text = Yaml.Lines("- '010'", "- \"0o10\"", "---", "k: |", "  010", "  0o10", "l: >", "  010");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a scalar after a tag is not checked and that a scalar after an anchor still is.
    /// </summary>
    [Fact]
    public void OctalValuesRule_Check_ScalarAfterTag_ReportsNothingButAfterAnchorIsChecked()
    {
        // Arrange: tagged numbers, with the explicit types of YAML, and an anchored number
        var text = Yaml.Lines("- !!str 010", "- !!int 0o10", "- !!int 010", "- &a 010", "- !!str &b 010", "- &c !!str 010", "- !!int &d 010");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: only the anchored number is reported
        Assert.Equal([new RuleFinding(4, 9, Implicit("010"))], findings);
    }

    /// <summary>
    ///     Validates that keys, values, and the entries of flow collections are checked.
    /// </summary>
    [Fact]
    public void OctalValuesRule_Check_KeysValuesAndFlowEntries_ReportsEach()
    {
        // Arrange: a number as key and as value, and numbers in flow collections
        var text = Yaml.Lines("010: 0o10", "---", "[010, 0o7]", "---", "{07: 0o1}");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: every number is reported at the column after it
        Assert.Equal(
            [
                new RuleFinding(1, 4, Implicit("010")),
                new RuleFinding(1, 10, Explicit("0o10")),
                new RuleFinding(3, 5, Implicit("010")),
                new RuleFinding(3, 10, Explicit("0o7")),
                new RuleFinding(5, 4, Implicit("07")),
                new RuleFinding(5, 9, Explicit("0o1"))
            ],
            findings);
    }

    /// <summary>
    ///     Validates that a key whose colon stands directly before the closing brace or bracket of a flow collection is
    ///     checked without the colon.
    /// </summary>
    [Fact]
    public void OctalValuesRule_Check_KeyBeforeClosingBracket_ReportsEndOfNumberWithoutColon()
    {
        // Arrange: a number as a key in a flow mapping and a flow sequence, with the colon before the closing token
        var text = Yaml.Lines("{010:}", "---", "[0o7:]");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the columns are just after the number, before the colon
        Assert.Equal([new RuleFinding(1, 5, Implicit("010")), new RuleFinding(3, 5, Explicit("0o7"))], findings);
    }

    /// <summary>
    ///     Validates that each option switches off its own check and leaves the other on.
    /// </summary>
    [Fact]
    public void OctalValuesRule_Check_Options_SwitchOffEachCheck()
    {
        // Arrange: one implicit and one explicit number
        var text = Yaml.Lines("a: 010", "b: 0o10");

        // Act: check with each combination of the options
        var both = Check(text, true, true);
        var onlyExplicit = Check(text, forbidImplicit: false);
        var onlyImplicit = Check(text, forbidExplicit: false);
        var neither = Check(text, false, false);

        // Assert: each option removes the findings of its own form only
        Assert.Equal([new RuleFinding(1, 7, Implicit("010")), new RuleFinding(2, 8, Explicit("0o10"))], both);
        Assert.Equal([new RuleFinding(2, 8, Explicit("0o10"))], onlyExplicit);
        Assert.Equal([new RuleFinding(1, 7, Implicit("010"))], onlyImplicit);
        Assert.Empty(neither);
    }

    /// <summary>
    ///     Validates that comments are not checked and that a comment after a number does not hide it.
    /// </summary>
    [Fact]
    public void OctalValuesRule_Check_Comments_AreNotChecked()
    {
        // Arrange: comments with numbers, and a number with a comment after it
        var text = Yaml.Lines("# 010", "a: 010 # 0o10", "b: x#010");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: only the number of the second line is reported
        Assert.Equal([new RuleFinding(2, 7, Implicit("010"))], findings);
    }

    /// <summary>
    ///     Validates that a plain scalar of several lines is one scalar and not a number.
    /// </summary>
    [Fact]
    public void OctalValuesRule_Check_MultiLinePlainScalar_ReportsNothing()
    {
        // Arrange: a plain scalar that folds two numbers into one value
        var text = Yaml.Lines("a: 07", "  07");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that carriage return line feed endings give the same findings as line feed endings.
    /// </summary>
    [Fact]
    public void OctalValuesRule_Check_CrlfAndLf_GiveSameFindings()
    {
        // Arrange: the same lines with both endings
        string[] lines = ["a: 010", "b: [0o10]"];

        // Act: check both
        var lf = Check(Yaml.Lines(lines));
        var crlf = Check(Yaml.LinesCrlf(lines));

        // Assert: the findings are the same
        Assert.Equal(2, lf.Count);
        Assert.Equal(lf, crlf);
    }

    /// <summary>
    ///     Validates that a text without a final line break is checked like one with it.
    /// </summary>
    [Fact]
    public void OctalValuesRule_Check_NoFinalLineBreak_ReportsLikeWithOne()
    {
        // Arrange: a number at the very end of the text
        var with = Yaml.Lines("a: 1", "b: 010");
        var without = Yaml.LinesWithoutFinalNewline("a: 1", "b: 010");

        // Act: check both
        var withFindings = Check(with);
        var withoutFindings = Check(without);

        // Assert: the same finding
        Assert.Equal([new RuleFinding(2, 7, Implicit("010"))], withFindings);
        Assert.Equal(withFindings, withoutFindings);
    }

    /// <summary>
    ///     Validates that the columns count code points, so that characters outside the Basic Multilingual Plane
    ///     do not shift a finding.
    /// </summary>
    [Fact]
    public void OctalValuesRule_Check_AstralCharacterBefore_ReportsCodePointColumn()
    {
        // Arrange: an emoji before the number in a flow sequence
        var text = Yaml.Lines("[\U0001F600, 010]");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the column counts the emoji once
        Assert.Equal([new RuleFinding(1, 8, Implicit("010"))], findings);
    }

    /// <summary>
    ///     Validates that every document of a text with several documents is checked.
    /// </summary>
    [Fact]
    public void OctalValuesRule_Check_SeveralDocuments_ChecksEachOne()
    {
        // Arrange: three documents, the last after an end marker
        var text = Yaml.Lines("---", "a: 010", "---", "b: 0o10", "...", "---", "c: 07");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding per document
        Assert.Equal(
            [new RuleFinding(2, 7, Implicit("010")), new RuleFinding(4, 8, Explicit("0o10")), new RuleFinding(7, 6, Implicit("07"))],
            findings);
    }

    /// <summary>
    ///     Validates that an empty text, and a text with only comments, has nothing to report.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("\n")]
    [InlineData("# 010\n")]
    [InlineData("---\n")]
    public void OctalValuesRule_Check_NoContent_ReportsNothing(string text)
    {
        // Arrange: a text without any scalar

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a syntax error does not stop the rule from checking the text before the error.
    /// </summary>
    [Fact]
    public void OctalValuesRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError()
    {
        // Arrange: a first line with a number, and a quoted scalar that is never closed
        var text = Yaml.Lines("a: 010", "b: 'x");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the finding before the error is reported
        Assert.Equal([new RuleFinding(1, 7, Implicit("010"))], findings);
    }

    /// <summary>
    ///     Validates that a failure before any token was settled leaves nothing to check and does not throw.
    /// </summary>
    [Theory]
    [InlineData("'x\n")]
    [InlineData("[010, 'x\n")]
    public void OctalValuesRule_Check_FailureBeforeContent_ReportsNothing(string text)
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
    public void OctalValuesRule_Create_NoOptions_CreatesRuleWithId()
    {
        // Arrange: no options

        // Act: create the rule
        var creation = Create();

        // Assert: a rule with the identifier and no problems
        Assert.Empty(creation.Problems);
        Assert.Equal("octal-values", Assert.IsType<OctalValuesRule>(creation.Rule).Id);
        Assert.Equal("octal-values", OctalValuesRule.Descriptor.Id);
    }

    /// <summary>
    ///     Validates that, by default, both forms are forbidden.
    /// </summary>
    [Fact]
    public void OctalValuesRule_Check_NoOptions_ForbidsBothForms()
    {
        // Arrange: one number of each form
        var text = Yaml.Lines("a: 010", "b: 0o10");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: both are reported
        Assert.Equal([new RuleFinding(1, 7, Implicit("010")), new RuleFinding(2, 8, Explicit("0o10"))], findings);
    }

    /// <summary>
    ///     Validates that a value that is not a boolean is reported with the option name and that no rule is created.
    /// </summary>
    [Theory]
    [InlineData("forbid-implicit-octal", "integer")]
    [InlineData("forbid-implicit-octal", "text")]
    [InlineData("forbid-implicit-octal", "quoted")]
    [InlineData("forbid-implicit-octal", "list")]
    [InlineData("forbid-explicit-octal", "integer")]
    [InlineData("forbid-explicit-octal", "text")]
    [InlineData("forbid-explicit-octal", "quoted")]
    [InlineData("forbid-explicit-octal", "list")]
    public void OctalValuesRule_Create_OptionOfWrongKind_ReportsOptionProblem(string option, string kind)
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
    public void OctalValuesRule_Create_UnknownAndInvalidOptions_AreReportedTogether()
    {
        // Arrange: an unknown option and an invalid value
        var creation = Create(("forbid-octal", OptionValue.Boolean(true)), ("forbid-explicit-octal", OptionValue.Integer(1)));

        // Act and assert: no rule, and both options are named
        Assert.Null(creation.Rule);
        Assert.Equal(["forbid-explicit-octal", "forbid-octal"], creation.Problems.Select(p => p.OptionName).Order(StringComparer.Ordinal));
        Assert.Contains(
            "the allowed options are: forbid-implicit-octal, forbid-explicit-octal",
            creation.Problems.First(p => p.OptionName == "forbid-octal").Message);
    }

    /// <summary>
    ///     Validates that a null document is rejected when the rule is called, not when the findings are read.
    /// </summary>
    [Fact]
    public void OctalValuesRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: a rule with the defaults
        var rule = CreateRule();

        // Act and assert: both calls throw without enumerating the result
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Check(null!)).ParamName);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.FindValues(null!)).ParamName);
    }

    /// <summary>
    ///     Validates that each finding has the exact span of the scalar and the decimal value that a fix writes in
    ///     place of an octal number, or the quoted text for a number that YAML 1.1 reads as text.
    /// </summary>
    [Theory]
    [InlineData("a: 010\n", 3, 6, "8")]
    [InlineData("a: 0777\n", 3, 7, "511")]
    [InlineData("a: 00\n", 3, 5, "0")]
    [InlineData("a: 07\n", 3, 5, "7")]
    [InlineData("a: 0000000\n", 3, 10, "0")]
    [InlineData("a: 0777777777777777777777777777777\n", 3, 34, "1237940039285380274899124223")]
    [InlineData("a: 0o10\n", 3, 7, "'0o10'")]
    [InlineData("a: 0o0\n", 3, 6, "'0o0'")]
    [InlineData("010: x\n", 0, 3, "8")]
    [InlineData("- [x, 011]\n", 6, 9, "9")]
    public void OctalValuesRule_Analyze_Finding_HasSpanAndReplacement(string text, int start, int end, string replacement)
    {
        // Arrange: a document with one octal number

        // Act: analyze with the defaults
        var findings = CreateRule().FindValues(SourceDocument.Create(text)).ToList();

        // Assert: the finding carries the span of the number and its replacement
        Assert.Equal(new ValueEdit(start, end, replacement), Assert.Single(findings).Edit);
    }

    /// <summary>
    ///     Validates that in a document that declares YAML 1.2 the replacement is the value of YAML 1.2.
    /// </summary>
    [Fact]
    public void OctalValuesRule_Analyze_Yaml12Document_ReplacesWithYaml12Value()
    {
        // Arrange: octal numbers in a document with the directive
        var text = Yaml.Lines("%YAML 1.2", "---", "a: 010", "b: 0o10", "c: 0000");

        // Act: analyze with the defaults
        var findings = CreateRule().FindValues(SourceDocument.Create(text)).ToList();

        // Assert: the leading zeros of the first form are dropped, and the second form is the decimal value
        Assert.Equal(["10", "8", "0"], findings.Select(f => f.Edit!.Value.Replacement));
    }

    /// <summary>
    ///     Validates that the findings of the analysis are those of the check, and that applying all edits leaves a
    ///     text without a finding.
    /// </summary>
    [Fact]
    public void OctalValuesRule_Analyze_ApplyingEdits_LeavesNoFinding()
    {
        // Arrange: a document with octal numbers in keys, values, and flow collections, and a comment
        var text = Yaml.Lines("010: 0o10 # 011", "list: [07, 0o7, &a 077]", "? 0o17", ": *a");
        var rule = CreateRule();
        var document = SourceDocument.Create(text);

        // Act: analyze, apply the edits, and check the edited text
        var findings = rule.FindValues(document).ToList();
        var edited = Apply(text, findings.Select(f => f.Edit!.Value));
        var remaining = rule.Check(SourceDocument.Create(edited)).ToList();

        // Assert: the analysis reports the findings of the check, and the edited text has none
        Assert.Equal(rule.Check(document), findings.Select(f => f.Finding));
        Assert.Equal(6, findings.Count);
        Assert.Empty(remaining);
    }

    /// <summary>
    ///     Validates that the fix writes an implicit octal number as its decimal value under YAML 1.1 and an
    ///     explicit one as the text that YAML 1.1 reads, keeping the data and everything else.
    /// </summary>
    [Theory]
    [InlineData("a: 010\n", "a: 8\n")]
    [InlineData("a: 0755 # mode\n", "a: 493 # mode\n")]
    [InlineData("a: 00\n", "a: 0\n")]
    [InlineData("010: x\n", "8: x\n")]
    [InlineData("a: [010, 0o10]\n", "a: [8, '0o10']\n")]
    [InlineData("- 017\n- 0o17\n", "- 15\n- '0o17'\n")]
    [InlineData("a: 010\r\nb: 011\r\n", "a: 8\r\nb: 9\r\n")]
    [InlineData("a: 010\n---\nb: 020\n", "a: 8\n---\nb: 16\n")]
    [InlineData("a: 010", "a: 8")]
    [InlineData("a: 0.5\nb: 018\nc: \"010\"\nd: !!str 010\ne: 0x10\nf: -010\ng: 1_0\nh: 10\n", "a: 0.5\nb: 018\nc: \"010\"\nd: !!str 010\ne: 0x10\nf: -010\ng: 1_0\nh: 10\n")]
    [InlineData("a: 010\nb: |\n  010\n# 010\n", "a: 8\nb: |\n  010\n# 010\n")]
    [InlineData("a: [010\n", "a: [010\n")]
    [InlineData("", "")]
    public void OctalValuesRule_Fix_Numbers_AreWrittenWithTheirValue(string text, string expected)
    {
        // Arrange: implicit and explicit octal numbers in values, keys, flow collections, and several documents

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(text, "octal-values");

        // Assert: the numbers are replaced, nothing else changed, and nothing was refused
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RefusedFixes);
    }

    /// <summary>
    ///     Validates that each option switches off the fix of its form.
    /// </summary>
    [Theory]
    [InlineData("a: 010\nb: 0o10\n", false, true, "a: 010\nb: '0o10'\n")]
    [InlineData("a: 010\nb: 0o10\n", true, false, "a: 8\nb: 0o10\n")]
    [InlineData("a: 010\nb: 0o10\n", false, false, "a: 010\nb: 0o10\n")]
    public void OctalValuesRule_Fix_Options_AreHonored(string text, bool forbidImplicit, bool forbidExplicit, string expected)
    {
        // Arrange: one number of each form

        // Act: fix with the options
        var fixedFile = FixSupport.FixOnly(
            text,
            "octal-values",
            RuleFixing.Bool("forbid-implicit-octal", forbidImplicit),
            RuleFixing.Bool("forbid-explicit-octal", forbidExplicit));

        // Assert: only the forbidden form is replaced
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that a number in a document that declares YAML 1.2 is reported but not fixed, because its
    ///     value there is not the value that the data check compares.
    /// </summary>
    [Theory]
    [InlineData("%YAML 1.2\n---\na: 010\n")]
    [InlineData("%YAML 1.2\n---\na: 0o10\n")]
    public void OctalValuesRule_Fix_Yaml12Document_StaysAsAProblem(string text)
    {
        // Arrange: a document that declares YAML 1.2

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(text, "octal-values");

        // Assert: the text is unchanged and the problem is not fixable
        Assert.Equal(text, fixedFile.FixedText);
        var problem = Assert.Single(fixedFile.RemainingProblems);
        Assert.False(problem.Fixable);
    }

    /// <summary>
    ///     Validates the contract of the rule as a fixable rule: partially fixable, only with the unsafe fixes.
    /// </summary>
    [Fact]
    public void OctalValuesRule_Analyze_Contract_PartialFixabilityUnsafeContentPhaseAndYaml12ValuesRelaxation()
    {
        // Arrange: the rule created with the defaults
        var rule = RuleFixing.Create(OctalValuesRule.Descriptor);

        // Act and assert: the catalog and the rule agree, and the arguments are validated
        Assert.Equal(RuleFixability.Partial, RuleCatalog.GetFixability("octal-values"));
        Assert.Equal(FixSafety.Unsafe, RuleCatalog.GetFixSafety("octal-values"));
        Assert.Equal(FixSafety.Unsafe, rule.Safety);
        Assert.Equal(FixPhase.Content, rule.Phase);
        Assert.Equal(DataRelaxation.Yaml12Values, rule.Relaxation);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Analyze(null!, FixContext.Default)).ParamName);
        Assert.Equal("context", Assert.Throws<ArgumentNullException>(() => rule.Analyze(SourceDocument.Create("a: 1\n"), null!)).ParamName);
    }

    /// <summary>
    ///     Validates that the fix of a finding replaces exactly the scalar.
    /// </summary>
    [Fact]
    public void OctalValuesRule_Analyze_Finding_HasTheReplacementOfTheScalarAsItsEdit()
    {
        // Arrange: one implicit octal number

        // Act: analyze with the defaults
        var fix = Assert.Single(RuleFixing.Analyze(OctalValuesRule.Descriptor, "a: 010\n"));

        // Assert: one edit that replaces the number with its value
        Assert.Equal([TextEdit.Replace(3, 6, "8")], fix.Edits);
    }
}
