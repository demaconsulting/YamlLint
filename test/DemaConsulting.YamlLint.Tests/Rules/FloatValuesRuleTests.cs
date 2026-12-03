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
///     Unit tests for <see cref="FloatValuesRule"/>.
/// </summary>
/// <remarks>
///     The expected findings are the output of yamllint 1.38 for the same texts. Documents are built from lines
///     where line endings and a missing final line feed matter. Directive comments are applied by the linting
///     engine, not by the rule; the engine tests cover them.
/// </remarks>
public class FloatValuesRuleTests
{
    /// <summary>
    ///     The names of the four options, in the order that the rule lists them.
    /// </summary>
    private static readonly string[] OptionNames =
        ["require-numeral-before-decimal", "forbid-scientific-notation", "forbid-nan", "forbid-inf"];

    /// <summary>
    ///     Builds the message of a finding for a decimal that has no digit before the point.
    /// </summary>
    /// <param name="value">The number as written.</param>
    /// <returns>The message.</returns>
    private static string Numeral(string value) => $"forbidden decimal missing 0 prefix \"{value}\"";

    /// <summary>
    ///     Builds the message of a finding for a number with an exponent.
    /// </summary>
    /// <param name="value">The number as written.</param>
    /// <returns>The message.</returns>
    private static string Scientific(string value) => $"forbidden scientific notation \"{value}\"";

    /// <summary>
    ///     Builds the message of a finding for a value that is not a number.
    /// </summary>
    /// <param name="value">The value as written.</param>
    /// <returns>The message.</returns>
    private static string Nan(string value) => $"forbidden not a number value \"{value}\"";

    /// <summary>
    ///     Builds the message of a finding for an infinite value.
    /// </summary>
    /// <param name="value">The value as written.</param>
    /// <returns>The message.</returns>
    private static string Inf(string value) => $"forbidden infinite value \"{value}\"";

    /// <summary>
    ///     Creates the rule from the given options.
    /// </summary>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The creation result.</returns>
    private static RuleCreation Create(params (string Name, OptionValue Value)[] options) =>
        FloatValuesRule.Descriptor.Create(options.ToDictionary(o => o.Name, o => o.Value));

    /// <summary>
    ///     Creates the rule with the given options switched on.
    /// </summary>
    /// <param name="enabled">The names of the options that are set to <see langword="true"/>.</param>
    /// <returns>The rule.</returns>
    private static FloatValuesRule CreateRule(params string[] enabled) =>
        Assert.IsType<FloatValuesRule>(Create([.. enabled.Select(name => (name, OptionValue.Boolean(true)))]).Rule);

    /// <summary>
    ///     Checks a text with a rule that has the given options switched on.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="enabled">The names of the options that are set to <see langword="true"/>.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string text, params string[] enabled) =>
        [.. CreateRule(enabled).Check(SourceDocument.Create(text))];

    /// <summary>
    ///     Applies the edits of a rule to a text, from the last edit to the first.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="edits">The edits, in document order and without overlap.</param>
    /// <returns>The edited text.</returns>
    private static string Apply(string text, IEnumerable<ValueEdit> edits) =>
        edits.Reverse().Aggregate(text, (current, edit) => current[..edit.StartIndex] + edit.Replacement + current[edit.EndIndex..]);

    /// <summary>
    ///     Validates that a decimal that starts with the point is reported at its first character when the option
    ///     is on.
    /// </summary>
    /// <param name="value">The number.</param>
    [Theory]
    [InlineData(".5")]
    [InlineData(".0")]
    [InlineData("-.5")]
    [InlineData("+.5")]
    [InlineData(".5e3")]
    [InlineData(".5E-3")]
    [InlineData("-.5e+3")]
    public void FloatValuesRule_Check_MissingNumeral_ReportsAtStartOfNumber(string value)
    {
        // Arrange: a number whose point has no digit before it
        var text = Yaml.Lines("a: " + value);

        // Act: check with the option on
        var findings = Check(text, "require-numeral-before-decimal");

        // Assert: one finding at the first character
        Assert.Equal([new RuleFinding(1, 4, Numeral(value))], findings);
    }

    /// <summary>
    ///     Validates that numbers and text that are not decimals without a digit before the point are not reported
    ///     by the option.
    /// </summary>
    /// <param name="value">The value.</param>
    [Theory]
    [InlineData("0.5")]
    [InlineData("5.")]
    [InlineData(".")]
    [InlineData(".e3")]
    [InlineData(".5_0")]
    [InlineData(".5.5")]
    [InlineData("--.5")]
    [InlineData(".5e")]
    [InlineData("5")]
    [InlineData("1.5")]
    [InlineData(".5 .5")]
    public void FloatValuesRule_Check_NumeralPresent_ReportsNothing(string value)
    {
        // Arrange: a value that the option does not report
        var text = Yaml.Lines("a: " + value);

        // Act: check with the option on
        var findings = Check(text, "require-numeral-before-decimal");

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a number with an exponent is reported at its first character when the option is on.
    /// </summary>
    /// <param name="value">The number.</param>
    [Theory]
    [InlineData("1e3")]
    [InlineData("1.e3")]
    [InlineData("1.5e+3")]
    [InlineData("10e-6")]
    [InlineData("1E5")]
    [InlineData("-1e-3")]
    [InlineData("+2.50e2")]
    [InlineData("0e0")]
    [InlineData("0.0e5")]
    [InlineData(".5e3")]
    [InlineData(".5E-3")]
    [InlineData("12345678901234567890e-30")]
    public void FloatValuesRule_Check_ScientificNotation_ReportsAtStartOfNumber(string value)
    {
        // Arrange: a number with an exponent
        var text = Yaml.Lines("a: " + value);

        // Act: check with the option on
        var findings = Check(text, "forbid-scientific-notation");

        // Assert: one finding at the first character
        Assert.Equal([new RuleFinding(1, 4, Scientific(value))], findings);
    }

    /// <summary>
    ///     Validates that numbers and text without a complete exponent are not reported by the option.
    /// </summary>
    /// <param name="value">The value.</param>
    [Theory]
    [InlineData("1_0e3")]
    [InlineData("1.5e")]
    [InlineData("1.5e+")]
    [InlineData("e5")]
    [InlineData("1.0")]
    [InlineData("12")]
    [InlineData("1_000.5")]
    [InlineData("1e3e3")]
    [InlineData("1e3 1")]
    [InlineData("0x1e3")]
    [InlineData("--1e3")]
    public void FloatValuesRule_Check_NoExponent_ReportsNothing(string value)
    {
        // Arrange: a value that the option does not report
        var text = Yaml.Lines("a: " + value);

        // Act: check with the option on
        var findings = Check(text, "forbid-scientific-notation");

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the values that are not a number are reported when the option is on, and that other
    ///     spellings are not.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="reported">Whether the value is reported.</param>
    [Theory]
    [InlineData(".nan", true)]
    [InlineData(".NaN", true)]
    [InlineData(".NAN", true)]
    [InlineData(".Nan", false)]
    [InlineData(".nAn", false)]
    [InlineData("-.nan", false)]
    [InlineData("+.nan", false)]
    [InlineData("nan", false)]
    [InlineData(".nan!", false)]
    public void FloatValuesRule_Check_NotANumber_ReportsOnlyTheThreeSpellings(string value, bool reported)
    {
        // Arrange: a value that may be one of the spellings
        var text = Yaml.Lines("a: " + value);

        // Act: check with the option on
        var findings = Check(text, "forbid-nan");

        // Assert: the three spellings are reported at their first character
        Assert.Equal(reported ? [new RuleFinding(1, 4, Nan(value))] : [], findings);
    }

    /// <summary>
    ///     Validates that the infinite values are reported when the option is on, with an optional sign, and that
    ///     other spellings are not.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="reported">Whether the value is reported.</param>
    [Theory]
    [InlineData(".inf", true)]
    [InlineData("-.inf", true)]
    [InlineData("+.Inf", true)]
    [InlineData(".INF", true)]
    [InlineData(".iNf", false)]
    [InlineData("inf", false)]
    [InlineData("--.inf", false)]
    [InlineData(".inf!", false)]
    [InlineData(".Inf.", false)]
    public void FloatValuesRule_Check_Infinite_ReportsOnlyTheSpellings(string value, bool reported)
    {
        // Arrange: a value that may be one of the spellings
        var text = Yaml.Lines("a: " + value);

        // Act: check with the option on
        var findings = Check(text, "forbid-inf");

        // Assert: the spellings are reported at their first character
        Assert.Equal(reported ? [new RuleFinding(1, 4, Inf(value))] : [], findings);
    }

    /// <summary>
    ///     Validates that, with every option at its default, nothing is reported.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Check_NoOptions_ReportsNothing()
    {
        // Arrange: a document with every form that an option can report
        var text = Yaml.Lines("- .5", "- 1e3", "- .nan", "- .inf", "- -.Inf");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that each option reports its own forms only.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Check_Options_ReportEachOwnForms()
    {
        // Arrange: a document with one of each form
        var text = Yaml.Lines("- .5", "- 10e-6", "- .NaN", "- -.inf");

        // Act: check with each option alone
        var numeral = Check(text, "require-numeral-before-decimal");
        var scientific = Check(text, "forbid-scientific-notation");
        var nan = Check(text, "forbid-nan");
        var inf = Check(text, "forbid-inf");
        var all = Check(text, OptionNames);

        // Assert: each option reports its own line, and all of them together report all lines
        Assert.Equal([new RuleFinding(1, 3, Numeral(".5"))], numeral);
        Assert.Equal([new RuleFinding(2, 3, Scientific("10e-6"))], scientific);
        Assert.Equal([new RuleFinding(3, 3, Nan(".NaN"))], nan);
        Assert.Equal([new RuleFinding(4, 3, Inf("-.inf"))], inf);
        Assert.Equal(
            [
                new RuleFinding(1, 3, Numeral(".5")),
                new RuleFinding(2, 3, Scientific("10e-6")),
                new RuleFinding(3, 3, Nan(".NaN")),
                new RuleFinding(4, 3, Inf("-.inf"))
            ],
            all);
    }

    /// <summary>
    ///     Validates that a number that breaks two options is reported once for each, in the order of the messages
    ///     of yamllint.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Check_NumberBreakingTwoOptions_ReportsBothInOrder()
    {
        // Arrange: a decimal without a digit before the point, with an exponent
        var text = Yaml.Lines("a: .5e3");

        // Act: check with both options on
        var findings = Check(text, "require-numeral-before-decimal", "forbid-scientific-notation");

        // Assert: the finding for the exponent comes before the finding for the missing digit
        Assert.Equal([new RuleFinding(1, 4, Scientific(".5e3")), new RuleFinding(1, 4, Numeral(".5e3"))], findings);
    }

    /// <summary>
    ///     Validates that quoted scalars and block scalars are text and are not checked.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Check_QuotedAndBlockScalars_ReportsNothing()
    {
        // Arrange: quoted numbers, and numbers as the lines of block scalars
        var text = Yaml.Lines("- '.5'", "- \"1e3\"", "- '.nan'", "---", "k: |", "  .5", "  1e3", "  .inf", "l: >", "  .nan");

        // Act: check with every option on
        var findings = Check(text, OptionNames);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a scalar after a tag is not checked and that a scalar after an anchor still is.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Check_ScalarAfterTag_ReportsNothingButAfterAnchorIsChecked()
    {
        // Arrange: tagged numbers, with the explicit types of YAML, and an anchored number
        var text = Yaml.Lines("- !!str .5", "- !!float 1e3", "- !!float .inf", "- &a .nan", "- !!str &b .5", "- &c !!str .5", "- !!float &d .nan");

        // Act: check with every option on
        var findings = Check(text, OptionNames);

        // Assert: only the anchored value is reported
        Assert.Equal([new RuleFinding(4, 6, Nan(".nan"))], findings);
    }

    /// <summary>
    ///     Validates that keys, values, and the entries of flow collections are checked.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Check_KeysValuesAndFlowEntries_ReportsEach()
    {
        // Arrange: a number as key and as value, and numbers in flow collections
        var text = Yaml.Lines("1e3: .5", "---", "[.5, 2e1]", "---", "{.inf: .nan}");

        // Act: check with every option on
        var findings = Check(text, OptionNames);

        // Assert: every number is reported at its first character
        Assert.Equal(
            [
                new RuleFinding(1, 1, Scientific("1e3")),
                new RuleFinding(1, 6, Numeral(".5")),
                new RuleFinding(3, 2, Numeral(".5")),
                new RuleFinding(3, 6, Scientific("2e1")),
                new RuleFinding(5, 2, Inf(".inf")),
                new RuleFinding(5, 8, Nan(".nan"))
            ],
            findings);
    }

    /// <summary>
    ///     Validates that a key whose colon stands directly before the closing brace or bracket of a flow collection is
    ///     checked without the colon.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Check_KeyBeforeClosingBracket_IsChecked()
    {
        // Arrange: numbers as keys in a flow mapping and a flow sequence, with the colon before the closing token
        var text = Yaml.Lines("{.5:}", "---", "[1e3:]");

        // Act: check with the options for the numeral and the exponent on
        var findings = Check(text, "require-numeral-before-decimal", "forbid-scientific-notation");

        // Assert: both numbers are reported at their first character
        Assert.Equal([new RuleFinding(1, 2, Numeral(".5")), new RuleFinding(3, 2, Scientific("1e3"))], findings);
    }

    /// <summary>
    ///     Validates that comments are not checked and that a comment after a number does not hide it.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Check_Comments_AreNotChecked()
    {
        // Arrange: comments with numbers, and a number with a comment after it
        var text = Yaml.Lines("# .5", "a: .5 # 1e3", "b: x#.5");

        // Act: check with every option on
        var findings = Check(text, OptionNames);

        // Assert: only the number of the second line is reported
        Assert.Equal([new RuleFinding(2, 4, Numeral(".5"))], findings);
    }

    /// <summary>
    ///     Validates that a plain scalar of several lines is one scalar and not a number.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Check_MultiLinePlainScalar_ReportsNothing()
    {
        // Arrange: a plain scalar that folds two numbers into one value
        var text = Yaml.Lines("a: .5", "  .6", "b: 1e3 1e3");

        // Act: check with every option on
        var findings = Check(text, OptionNames);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that carriage return line feed endings give the same findings as line feed endings.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Check_CrlfAndLf_GiveSameFindings()
    {
        // Arrange: the same lines with both endings
        string[] lines = ["a: .5", "b: [1e3]"];

        // Act: check both
        var lf = Check(Yaml.Lines(lines), OptionNames);
        var crlf = Check(Yaml.LinesCrlf(lines), OptionNames);

        // Assert: the findings are the same
        Assert.Equal(2, lf.Count);
        Assert.Equal(lf, crlf);
    }

    /// <summary>
    ///     Validates that a text without a final line break is checked like one with it.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Check_NoFinalLineBreak_ReportsLikeWithOne()
    {
        // Arrange: a number at the very end of the text
        var with = Yaml.Lines("a: 1", "b: .inf");
        var without = Yaml.LinesWithoutFinalNewline("a: 1", "b: .inf");

        // Act: check both
        var withFindings = Check(with, "forbid-inf");
        var withoutFindings = Check(without, "forbid-inf");

        // Assert: the same finding
        Assert.Equal([new RuleFinding(2, 4, Inf(".inf"))], withFindings);
        Assert.Equal(withFindings, withoutFindings);
    }

    /// <summary>
    ///     Validates that the columns count code points, so that characters outside the Basic Multilingual Plane
    ///     do not shift a finding.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Check_AstralCharacterBefore_ReportsCodePointColumn()
    {
        // Arrange: an emoji before the number in a flow sequence
        var text = Yaml.Lines("[\U0001F600, .5]");

        // Act: check with the option on
        var findings = Check(text, "require-numeral-before-decimal");

        // Assert: the column counts the emoji once
        Assert.Equal([new RuleFinding(1, 5, Numeral(".5"))], findings);
    }

    /// <summary>
    ///     Validates that every document of a text with several documents is checked.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Check_SeveralDocuments_ChecksEachOne()
    {
        // Arrange: three documents, the last after an end marker
        var text = Yaml.Lines("---", "a: .5", "---", "b: 1e3", "...", "---", "c: .nan");

        // Act: check with every option on
        var findings = Check(text, OptionNames);

        // Assert: one finding per document
        Assert.Equal(
            [new RuleFinding(2, 4, Numeral(".5")), new RuleFinding(4, 4, Scientific("1e3")), new RuleFinding(7, 4, Nan(".nan"))],
            findings);
    }

    /// <summary>
    ///     Validates that an empty text, and a text with only comments, has nothing to report.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("\n")]
    [InlineData("# .5\n")]
    [InlineData("---\n")]
    public void FloatValuesRule_Check_NoContent_ReportsNothing(string text)
    {
        // Arrange: a text without any scalar

        // Act: check with every option on
        var findings = Check(text, OptionNames);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a syntax error does not stop the rule from checking the text before the error.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError()
    {
        // Arrange: a first line with a number, and a quoted scalar that is never closed
        var text = Yaml.Lines("a: .5", "b: 'x");

        // Act: check with every option on
        var findings = Check(text, OptionNames);

        // Assert: the finding before the error is reported
        Assert.Equal([new RuleFinding(1, 4, Numeral(".5"))], findings);
    }

    /// <summary>
    ///     Validates that a failure before any token was settled leaves nothing to check and does not throw.
    /// </summary>
    [Theory]
    [InlineData("'x\n")]
    [InlineData("[.5, 'x\n")]
    public void FloatValuesRule_Check_FailureBeforeContent_ReportsNothing(string text)
    {
        // Arrange: a text on which the scanner fails before it has settled the first tokens
        Assert.NotNull(SourceDocument.Create(text).Tokens.Failure);

        // Act: check with every option on
        var findings = Check(text, OptionNames);

        // Assert: nothing is reported and nothing is thrown
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the option defaults are accepted and that the rule has its identifier.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Create_NoOptions_CreatesRuleWithId()
    {
        // Arrange: no options

        // Act: create the rule
        var creation = Create();

        // Assert: a rule with the identifier and no problems
        Assert.Empty(creation.Problems);
        Assert.Equal("float-values", Assert.IsType<FloatValuesRule>(creation.Rule).Id);
        Assert.Equal("float-values", FloatValuesRule.Descriptor.Id);
    }

    /// <summary>
    ///     Validates that a value that is not a boolean is reported with the option name and that no rule is created.
    /// </summary>
    /// <param name="option">The option name.</param>
    /// <param name="kind">The kind of the invalid value.</param>
    [Theory]
    [InlineData("require-numeral-before-decimal", "integer")]
    [InlineData("require-numeral-before-decimal", "text")]
    [InlineData("require-numeral-before-decimal", "quoted")]
    [InlineData("require-numeral-before-decimal", "list")]
    [InlineData("forbid-scientific-notation", "integer")]
    [InlineData("forbid-scientific-notation", "text")]
    [InlineData("forbid-scientific-notation", "quoted")]
    [InlineData("forbid-scientific-notation", "list")]
    [InlineData("forbid-nan", "integer")]
    [InlineData("forbid-nan", "text")]
    [InlineData("forbid-nan", "quoted")]
    [InlineData("forbid-nan", "list")]
    [InlineData("forbid-inf", "integer")]
    [InlineData("forbid-inf", "text")]
    [InlineData("forbid-inf", "quoted")]
    [InlineData("forbid-inf", "list")]
    public void FloatValuesRule_Create_OptionOfWrongKind_ReportsOptionProblem(string option, string kind)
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
    public void FloatValuesRule_Create_UnknownAndInvalidOptions_AreReportedTogether()
    {
        // Arrange: an unknown option and an invalid value
        var creation = Create(("forbid-exponent", OptionValue.Boolean(true)), ("forbid-nan", OptionValue.Integer(1)));

        // Act and assert: no rule, and both options are named
        Assert.Null(creation.Rule);
        Assert.Equal(["forbid-exponent", "forbid-nan"], creation.Problems.Select(p => p.OptionName).Order(StringComparer.Ordinal));
        Assert.Contains(
            "the allowed options are: require-numeral-before-decimal, forbid-scientific-notation, forbid-nan, forbid-inf",
            creation.Problems.First(p => p.OptionName == "forbid-exponent").Message);
    }

    /// <summary>
    ///     Validates that a null document is rejected when the rule is called, not when the findings are read.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: a rule with the defaults
        var rule = CreateRule();

        // Act and assert: both calls throw without enumerating the result
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Check(null!)).ParamName);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.FindValues(null!)).ParamName);
    }

    /// <summary>
    ///     Validates that each finding has the exact span of the scalar and the canonical replacement of a fix: a
    ///     zero before the point, and a number with an exponent written out as a plain decimal.
    /// </summary>
    /// <param name="value">The number as written.</param>
    /// <param name="replacement">The replacement with every option on.</param>
    [Theory]
    [InlineData(".5", "0.5")]
    [InlineData("-.5", "-0.5")]
    [InlineData("+.5", "+0.5")]
    [InlineData(".5e3", "500.0")]
    [InlineData("10e-6", "0.00001")]
    [InlineData("1e3", "1000.0")]
    [InlineData("1.e3", "1000.0")]
    [InlineData("1E5", "100000.0")]
    [InlineData("1.5e+3", "1500.0")]
    [InlineData("-1e-3", "-0.001")]
    [InlineData("+2.50e2", "+250.0")]
    [InlineData("0e0", "0.0")]
    [InlineData("0.0e5", "0.0")]
    [InlineData("123.456e2", "12345.6")]
    [InlineData("123.456e-2", "1.23456")]
    [InlineData("100e-2", "1.0")]
    [InlineData("0.001e3", "1.0")]
    [InlineData("1.5e0", "1.5")]
    [InlineData("12345678901234567890e-30", "0.00000000001234567890123456789")]
    public void FloatValuesRule_Analyze_Finding_HasSpanAndReplacement(string value, string replacement)
    {
        // Arrange: a document with one number, preceded by a key
        var text = Yaml.Lines("a: " + value);

        // Act: analyze with the options for the numeral and the exponent on
        var findings = CreateRule("require-numeral-before-decimal", "forbid-scientific-notation")
            .FindValues(SourceDocument.Create(text)).ToList();

        // Assert: every finding carries the span of the number and the same replacement
        Assert.NotEmpty(findings);
        Assert.All(findings, f => Assert.Equal(new ValueEdit(3, 3 + value.Length, replacement), f.Edit));
    }

    /// <summary>
    ///     Validates that the replacement applies only the options that are on.
    /// </summary>
    [Theory]
    [InlineData(".5e3", "require-numeral-before-decimal", "0.5e3")]
    [InlineData(".5e3", "forbid-scientific-notation", "500.0")]
    [InlineData("-.5E-3", "require-numeral-before-decimal", "-0.5E-3")]
    [InlineData("1e3", "forbid-scientific-notation", "1000.0")]
    [InlineData(".5", "require-numeral-before-decimal", "0.5")]
    public void FloatValuesRule_Analyze_Replacement_AppliesOnlyEnabledOptions(string value, string option, string replacement)
    {
        // Arrange: a document with one number

        // Act: analyze with one option on
        var findings = CreateRule(option).FindValues(SourceDocument.Create(Yaml.Lines("a: " + value))).ToList();

        // Assert: the replacement changes only what that option forbids
        Assert.Equal(replacement, Assert.Single(findings).Edit!.Value.Replacement);
    }

    /// <summary>
    ///     Validates that a number with an exponent that is too large to write out, and the values that are not a
    ///     number or are infinite, are reported without an edit.
    /// </summary>
    [Theory]
    [InlineData("1e1001")]
    [InlineData("1e-1001")]
    [InlineData("1e99999999999")]
    [InlineData(".nan")]
    [InlineData("-.inf")]
    public void FloatValuesRule_Analyze_NoCanonicalForm_HasNoEdit(string value)
    {
        // Arrange: a document with one value
        var text = Yaml.Lines("a: " + value);

        // Act: analyze with every option on
        var findings = CreateRule(OptionNames).FindValues(SourceDocument.Create(text)).ToList();

        // Assert: the value is reported without an edit
        Assert.Null(Assert.Single(findings).Edit);
    }

    /// <summary>
    ///     Validates that the exponent at the limit is still written out.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Analyze_ExponentAtTheLimit_IsWrittenOut()
    {
        // Arrange: numbers whose exponents are 1000 and -1000
        var text = Yaml.Lines("- 1e1000", "- 1e-1000");

        // Act: analyze with the option on
        var findings = CreateRule("forbid-scientific-notation").FindValues(SourceDocument.Create(text)).ToList();

        // Assert: both are written out in full
        Assert.Equal("1" + new string('0', 1000) + ".0", findings[0].Edit!.Value.Replacement);
        Assert.Equal("0." + new string('0', 999) + "1", findings[1].Edit!.Value.Replacement);
    }

    /// <summary>
    ///     Validates that the findings of the analysis are those of the check, and that applying all edits leaves a
    ///     text without a finding.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Analyze_ApplyingEdits_LeavesNoFinding()
    {
        // Arrange: a document with numbers in keys, values, and flow collections, and a comment
        var text = Yaml.Lines(".5: 1e3 # .7", "list: [-.5, 2.5E-2, &a +1.e2]", "? 3e1", ": *a");
        var rule = CreateRule("require-numeral-before-decimal", "forbid-scientific-notation");
        var document = SourceDocument.Create(text);

        // Act: analyze, apply the edits, and check the edited text
        var findings = rule.FindValues(document).ToList();
        var edited = Apply(text, findings.Select(f => f.Edit!.Value).Distinct());
        var remaining = rule.Check(SourceDocument.Create(edited)).ToList();

        // Assert: the analysis reports the findings of the check, and the edited text has none
        Assert.Equal(rule.Check(document), findings.Select(f => f.Finding));
        Assert.Equal(6, findings.Count);
        Assert.Empty(remaining);
    }

    /// <summary>
    ///     Validates that the fix writes a decimal without a missing zero and a number with an exponent as a plain
    ///     decimal with the same value, and leaves the data and everything else unchanged.
    /// </summary>
    [Theory]
    [InlineData("a: .5\n", "a: 0.5\n")]
    [InlineData("a: 1.0e-3\n", "a: 0.001\n")]
    [InlineData("a: 1.5e+3\n", "a: 1500.0\n")]
    [InlineData("a: .5e-3\n", "a: 0.0005\n")]
    [InlineData("a: 12.5E+1\n", "a: 125.0\n")]
    [InlineData("a: [.5, 1.0e-1]\n", "a: [0.5, 0.1]\n")]
    [InlineData(".5: x\n", "0.5: x\n")]
    [InlineData("a: .5\r\nb: .25\r\n", "a: 0.5\r\nb: 0.25\r\n")]
    [InlineData("a: .5\n---\nb: .25\n", "a: 0.5\n---\nb: 0.25\n")]
    [InlineData("a: 0.5\nb: '.5'\nc: !!str .5\nd: |\n  .5\n# .5\ne: 1.5\n", "a: 0.5\nb: '.5'\nc: !!str .5\nd: |\n  .5\n# .5\ne: 1.5\n")]
    [InlineData("a: [.5\n", "a: [.5\n")]
    [InlineData("", "")]
    public void FloatValuesRule_Fix_Numbers_AreWrittenWithTheirValue(string text, string expected)
    {
        // Arrange: numbers with a missing zero and with an exponent, with both options on

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(
            text,
            "float-values",
            RuleFixing.Bool("require-numeral-before-decimal", true),
            RuleFixing.Bool("forbid-scientific-notation", true));

        // Assert: the numbers are replaced, nothing else changed, and nothing was refused
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RefusedFixes);
    }

    /// <summary>
    ///     Validates that a number is written out only when the new spelling loads as the same value under YAML
    ///     1.1, and that a forbidden not-a-number or infinite value has no fix: the problem stays.
    /// </summary>
    [Theory]
    [InlineData("a: 1e3\n", "forbid-scientific-notation")]
    [InlineData("a: 1.0e3\n", "forbid-scientific-notation")]
    [InlineData("a: 12e03\n", "forbid-scientific-notation")]
    [InlineData("a: -2E+05\n", "forbid-scientific-notation")]
    [InlineData("a: .5e3\n", "require-numeral-before-decimal")]
    [InlineData("a: -.5\n", "require-numeral-before-decimal")]
    [InlineData("a: +.25\n", "require-numeral-before-decimal")]
    [InlineData("a: .nan\n", "forbid-nan")]
    [InlineData("a: .NaN\n", "forbid-nan")]
    [InlineData("a: -.inf\n", "forbid-inf")]
    [InlineData("a: .INF\n", "forbid-inf")]
    public void FloatValuesRule_Fix_NumberWithoutSafeSpelling_StaysAsAProblem(string text, string option)
    {
        // Arrange: a number that YAML 1.1 reads as text or that no other spelling keeps

        // Act: fix with the one option on
        var fixedFile = FixSupport.FixOnly(text, "float-values", RuleFixing.Bool(option, true));

        // Assert: the text is unchanged and the problem is reported
        Assert.Equal(text, fixedFile.FixedText);
        var remaining = Assert.Single(fixedFile.RemainingProblems);
        Assert.False(remaining.Fixable);
    }

    /// <summary>
    ///     Validates the contract of the rule as a fixable rule: partially fixable, only with the unsafe fixes, in the
    ///     content phase, with the relaxation of the YAML 1.2 values.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Analyze_Contract_PartialFixabilityUnsafeContentPhaseAndYaml12ValuesRelaxation()
    {
        // Arrange: the rule created with the defaults
        var rule = RuleFixing.Create(FloatValuesRule.Descriptor);

        // Act and assert: the catalog and the rule agree, and the arguments are validated
        Assert.Equal(RuleFixability.Partial, RuleCatalog.GetFixability("float-values"));
        Assert.Equal(FixSafety.Unsafe, RuleCatalog.GetFixSafety("float-values"));
        Assert.Equal(FixSafety.Unsafe, rule.Safety);
        Assert.Equal(FixPhase.Content, rule.Phase);
        Assert.Equal(DataRelaxation.Yaml12Values, rule.Relaxation);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Analyze(null!, FixContext.Default)).ParamName);
        Assert.Equal("context", Assert.Throws<ArgumentNullException>(() => rule.Analyze(SourceDocument.Create("a: 1\n"), null!)).ParamName);
    }

    /// <summary>
    ///     Validates that the two findings of one scalar share one edit and that a finding without a safe spelling
    ///     has none.
    /// </summary>
    [Fact]
    public void FloatValuesRule_Analyze_Findings_ShareOneEditOrHaveNone()
    {
        // Arrange: a scalar with both a missing zero and an exponent, and a number that is text under YAML 1.1

        // Act: analyze with both options on
        var both = RuleFixing.Analyze(
            FloatValuesRule.Descriptor,
            "a: .5e-1\nb: 1e3\n",
            RuleFixing.Bool("require-numeral-before-decimal", true),
            RuleFixing.Bool("forbid-scientific-notation", true));

        // Assert: the first scalar has two findings with the same edit, the second has one finding and no edit
        Assert.Equal(3, both.Count);
        Assert.Equal([TextEdit.Replace(3, 8, "0.05")], both[0].Edits);
        Assert.Equal(both[0].Edits, both[1].Edits);
        Assert.False(both[2].IsFixable);
    }
}
