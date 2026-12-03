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
///     Unit tests for <see cref="TruthyRule"/>.
/// </summary>
/// <remarks>
///     The expected findings are the output of yamllint 1.38 for the same texts. Documents are built from lines
///     where line endings and a missing final line feed matter. Directive comments are applied by the linting
///     engine, not by the rule; the engine tests cover them.
/// </remarks>
public class TruthyRuleTests
{
    /// <summary>
    ///     The message with the default allowed words.
    /// </summary>
    private const string DefaultMessage = "truthy value should be one of [false, true]";

    /// <summary>
    ///     The 18 words that the option <c>allowed-values</c> accepts.
    /// </summary>
    private static readonly string[] AllWords =
    [
        "YES", "Yes", "yes", "NO", "No", "no", "TRUE", "True", "true", "FALSE", "False", "false", "ON", "On", "on",
        "OFF", "Off", "off"
    ];

    /// <summary>
    ///     Builds the message of a finding for the given allowed words.
    /// </summary>
    /// <param name="allowed">The allowed words in the order that the message lists them.</param>
    /// <returns>The message.</returns>
    private static string Message(params string[] allowed) => "truthy value should be one of [" + string.Join(", ", allowed) + "]";

    /// <summary>
    ///     Creates the rule from the given options.
    /// </summary>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The creation result.</returns>
    private static RuleCreation Create(params (string Name, OptionValue Value)[] options) =>
        TruthyRule.Descriptor.Create(options.ToDictionary(o => o.Name, o => o.Value));

    /// <summary>
    ///     Creates the rule with the given allowed words and key checking.
    /// </summary>
    /// <param name="allowed">The allowed words, or <see langword="null"/> for the default.</param>
    /// <param name="checkKeys">The value of <c>check-keys</c>, or <see langword="null"/> for the default.</param>
    /// <returns>The rule.</returns>
    private static TruthyRule CreateRule(string[]? allowed = null, bool? checkKeys = null)
    {
        var options = new List<(string, OptionValue)>();
        if (allowed is not null)
        {
            options.Add(("allowed-values", OptionValue.List(allowed)));
        }

        if (checkKeys is not null)
        {
            options.Add(("check-keys", OptionValue.Boolean(checkKeys.Value)));
        }

        return Assert.IsType<TruthyRule>(Create([.. options]).Rule);
    }

    /// <summary>
    ///     Checks a text with a rule created with the given options.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="allowed">The allowed words, or <see langword="null"/> for the default.</param>
    /// <param name="checkKeys">The value of <c>check-keys</c>, or <see langword="null"/> for the default.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string text, string[]? allowed = null, bool? checkKeys = null) =>
        [.. CreateRule(allowed, checkKeys).Check(SourceDocument.Create(text))];

    /// <summary>
    ///     Applies the edits of a rule to a text, from the last edit to the first.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="edits">The edits, in document order and without overlap.</param>
    /// <returns>The edited text.</returns>
    private static string Apply(string text, IEnumerable<ValueEdit> edits) =>
        edits.Reverse().Aggregate(text, (current, edit) => current[..edit.StartIndex] + edit.Replacement + current[edit.EndIndex..]);

    /// <summary>
    ///     Validates that, by default, every word of YAML 1.1 other than true and false is reported at its first
    ///     character.
    /// </summary>
    /// <param name="word">The word.</param>
    [Theory]
    [InlineData("YES")]
    [InlineData("Yes")]
    [InlineData("yes")]
    [InlineData("NO")]
    [InlineData("No")]
    [InlineData("no")]
    [InlineData("TRUE")]
    [InlineData("True")]
    [InlineData("FALSE")]
    [InlineData("False")]
    [InlineData("ON")]
    [InlineData("On")]
    [InlineData("on")]
    [InlineData("OFF")]
    [InlineData("Off")]
    [InlineData("off")]
    public void TruthyRule_Check_TruthyWords_ReportsEachNotAllowed(string word)
    {
        // Arrange: a value that is one of the words
        var text = Yaml.Lines("a: " + word);

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding at the first character of the word
        Assert.Equal([new RuleFinding(1, 4, DefaultMessage)], findings);
    }

    /// <summary>
    ///     Validates that the words true and false, which are allowed by default, and text that is not one of the 18
    ///     words, whatever it looks like, are not reported.
    /// </summary>
    /// <param name="word">The value.</param>
    [Theory]
    [InlineData("true")]
    [InlineData("false")]
    [InlineData("y")]
    [InlineData("n")]
    [InlineData("Y")]
    [InlineData("YEs")]
    [InlineData("yes!")]
    [InlineData("yes yes")]
    [InlineData("nope")]
    [InlineData("tRUE")]
    [InlineData("0")]
    [InlineData("~")]
    [InlineData("null")]
    public void TruthyRule_Check_AllowedAndOtherWords_ReportsNothing(string word)
    {
        // Arrange: a value that is allowed by default or is not one of the words
        var text = Yaml.Lines("a: " + word);

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the message lists the allowed words in ordinal order.
    /// </summary>
    [Fact]
    public void TruthyRule_Check_Message_ListsAllowedWordsInOrdinalOrder()
    {
        // Arrange: allowed words that are not in order, with a capital that sorts before the lower case words
        var text = Yaml.Lines("a: yes");

        // Act: check with the words
        var findings = Check(text, ["on", "true", "False"]);

        // Assert: the message lists them sorted by ordinal comparison
        Assert.Equal([new RuleFinding(1, 4, Message("False", "on", "true"))], findings);
    }

    /// <summary>
    ///     Validates that quoted scalars and block scalars are text and are not checked.
    /// </summary>
    [Fact]
    public void TruthyRule_Check_QuotedAndBlockScalars_ReportsNothing()
    {
        // Arrange: quoted words, and the words as the lines of block scalars
        var text = Yaml.Lines("- 'yes'", "- \"no\"", "- 'on': \"off\"", "---", "k: |", "  yes", "  no", "l: >", "  on");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a scalar after a tag is not checked and that a scalar after an anchor still is.
    /// </summary>
    [Fact]
    public void TruthyRule_Check_ScalarAfterTag_ReportsNothingButAfterAnchorIsChecked()
    {
        // Arrange: tagged words, with the explicit types of YAML, and an anchored word
        var text = Yaml.Lines("- !!str yes", "- !!bool on", "- !!bool \"false\"", "- ! no", "- &a yes", "- &b !!str no",
            "- !!str &c yes", "- !!bool &d yes");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: only the anchored word that has no tag is reported
        Assert.Equal([new RuleFinding(5, 6, DefaultMessage)], findings);
    }

    /// <summary>
    ///     Validates that the fix leaves a word with a tag and an anchor, in either order, as it is.
    /// </summary>
    [Theory]
    [InlineData("a: !!str &x yes\n")]
    [InlineData("a: &x !!str yes\n")]
    [InlineData("a: !!bool &x yes\n")]
    [InlineData("a: &x !!bool yes\n")]
    public void TruthyRule_Fix_TagAndAnchor_ChangesNothing(string text)
    {
        // Arrange: a word that has a tag and an anchor

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(text, "truthy");

        // Assert: no finding means no fix, and nothing was refused
        Assert.Equal(text, fixedFile.FixedText);
        Assert.Empty(fixedFile.RefusedFixes);
    }

    /// <summary>
    ///     Validates that keys and values of block and flow mappings are checked by default.
    /// </summary>
    [Fact]
    public void TruthyRule_Check_KeysAndValues_ReportsBoth()
    {
        // Arrange: a block mapping with a word as key and as value, and a flow mapping with words in a sequence
        var text = Yaml.Lines("yes: No", "---", "{yes: No, k: [on, off]}", "---", "? on", ": off");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: every word is reported, in document order
        Assert.Equal(
            [
                new RuleFinding(1, 1, DefaultMessage),
                new RuleFinding(1, 6, DefaultMessage),
                new RuleFinding(3, 2, DefaultMessage),
                new RuleFinding(3, 7, DefaultMessage),
                new RuleFinding(3, 15, DefaultMessage),
                new RuleFinding(3, 19, DefaultMessage),
                new RuleFinding(5, 3, DefaultMessage),
                new RuleFinding(6, 3, DefaultMessage)
            ],
            findings);
    }

    /// <summary>
    ///     Validates that a key whose colon stands directly before the closing brace or bracket of a flow collection is
    ///     checked without the colon.
    /// </summary>
    [Fact]
    public void TruthyRule_Check_KeyBeforeClosingBracket_IsChecked()
    {
        // Arrange: a word as a key in a flow mapping and a flow sequence, with the colon before the closing token
        var text = Yaml.Lines("{yes:}", "---", "[on:]");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: both words are reported at their first character
        Assert.Equal([new RuleFinding(1, 2, DefaultMessage), new RuleFinding(3, 2, DefaultMessage)], findings);
    }

    /// <summary>
    ///     Validates that the option <c>check-keys</c> set to false skips the keys of mappings only.
    /// </summary>
    [Fact]
    public void TruthyRule_Check_CheckKeysFalse_SkipsKeysOnly()
    {
        // Arrange: words as keys and as values, in block and flow mappings and in explicit keys
        var text = Yaml.Lines("yes: Yes", "on: On", "true: True", "---", "{no: No}", "---", "? off", ": Off", "---", "- on");

        // Act: check with the keys not checked
        var findings = Check(text, checkKeys: false);

        // Assert: only the values and the sequence entry are reported
        Assert.Equal(
            [
                new RuleFinding(1, 6, DefaultMessage),
                new RuleFinding(2, 5, DefaultMessage),
                new RuleFinding(3, 7, DefaultMessage),
                new RuleFinding(5, 6, DefaultMessage),
                new RuleFinding(8, 3, DefaultMessage),
                new RuleFinding(10, 3, DefaultMessage)
            ],
            findings);
    }

    /// <summary>
    ///     Validates that the option <c>allowed-values</c> sets which words are accepted.
    /// </summary>
    [Fact]
    public void TruthyRule_Check_AllowedValues_SetsTheAcceptedWords()
    {
        // Arrange: words that are accepted with the allowed values, and words that are not
        var accepted = Yaml.Lines("- yes", "- no", "- \"true\"", "- 'false'", "- foo", "- bar");
        var rejected = Yaml.Lines("- true", "- false", "- on", "- off");

        // Act: check both with yes and no allowed
        var acceptedFindings = Check(accepted, ["yes", "no"]);
        var rejectedFindings = Check(rejected, ["yes", "no"]);

        // Assert: the allowed words and the text pass, and the other words are reported with the allowed words
        Assert.Empty(acceptedFindings);
        Assert.Equal(
            [
                new RuleFinding(1, 3, Message("no", "yes")),
                new RuleFinding(2, 3, Message("no", "yes")),
                new RuleFinding(3, 3, Message("no", "yes")),
                new RuleFinding(4, 3, Message("no", "yes"))
            ],
            rejectedFindings);
    }

    /// <summary>
    ///     Validates that an empty list of allowed words reports every word, true and false included.
    /// </summary>
    [Fact]
    public void TruthyRule_Check_EmptyAllowedValues_ReportsEveryWord()
    {
        // Arrange: the words true and false
        var text = Yaml.Lines("a: true", "b: false");

        // Act: check with no allowed word
        var findings = Check(text, []);

        // Assert: both are reported with an empty list
        Assert.Equal([new RuleFinding(1, 4, Message()), new RuleFinding(2, 4, Message())], findings);
    }

    /// <summary>
    ///     Validates that every one of the 18 words is accepted when all are allowed.
    /// </summary>
    [Fact]
    public void TruthyRule_Check_AllWordsAllowed_ReportsNothing()
    {
        // Arrange: a sequence of all the words
        var text = Yaml.Lines([.. AllWords.Select(word => "- " + word)]);

        // Act: check with all of them allowed
        var findings = Check(text, AllWords);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a document that declares YAML 1.2 is checked only for the spellings of true and false.
    /// </summary>
    [Fact]
    public void TruthyRule_Check_Yaml12Directive_ChecksOnlyTrueAndFalse()
    {
        // Arrange: words in a document with the directive; the default allowed words are true and false
        var text = Yaml.Lines("%YAML 1.2", "---", "yes: 1", "on: 2", "true: 3", "True: 4");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: only the capitalized spelling of true is reported
        Assert.Equal([new RuleFinding(6, 1, DefaultMessage)], findings);
    }

    /// <summary>
    ///     Validates that the directive for YAML 1.1 and other directives leave the YAML 1.1 words checked.
    /// </summary>
    [Theory]
    [InlineData("%YAML 1.1")]
    [InlineData("%TAG !e! tag:example.com,2000:")]
    public void TruthyRule_Check_OtherDirective_ChecksAllWords(string directive)
    {
        // Arrange: a word in a document with the directive
        var text = Yaml.Lines(directive, "---", "yes: 1");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the word is reported
        Assert.Equal([new RuleFinding(3, 1, DefaultMessage)], findings);
    }

    /// <summary>
    ///     Validates that the declaration of YAML 1.2 ends at a document end marker, and as in yamllint not at a
    ///     document start marker.
    /// </summary>
    [Fact]
    public void TruthyRule_Check_Yaml12Directive_EndsAtDocumentEndMarker()
    {
        // Arrange: a declared document, a second document in the same stream, an end marker, and a third document
        var text = Yaml.Lines("%YAML 1.2", "---", "a: yes", "---", "b: yes", "c: True", "...", "---", "d: yes", "e: True");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the second document is still YAML 1.2, and the third reads the words of YAML 1.1
        Assert.Equal(
            [
                new RuleFinding(6, 4, DefaultMessage),
                new RuleFinding(9, 4, DefaultMessage),
                new RuleFinding(10, 4, DefaultMessage)
            ],
            findings);
    }

    /// <summary>
    ///     Validates that comments are not checked and that a comment after a word does not hide it.
    /// </summary>
    [Fact]
    public void TruthyRule_Check_Comments_AreNotChecked()
    {
        // Arrange: comments with words, and a word with a comment after it
        var text = Yaml.Lines("# yes", "a: yes # yes", "b: 'on' # off", "c: x#yes");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: only the word of the second line is reported
        Assert.Equal([new RuleFinding(2, 4, DefaultMessage)], findings);
    }

    /// <summary>
    ///     Validates that a plain scalar of several lines is one scalar and not a word.
    /// </summary>
    [Fact]
    public void TruthyRule_Check_MultiLinePlainScalar_ReportsNothing()
    {
        // Arrange: a plain scalar that folds the words yes and no into one value
        var text = Yaml.Lines("a: yes", "  no", "b: yes", "", "  no");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that carriage return line feed endings give the same findings as line feed endings.
    /// </summary>
    [Fact]
    public void TruthyRule_Check_CrlfAndLf_GiveSameFindings()
    {
        // Arrange: the same lines with both endings
        string[] lines = ["a: yes", "b: [No, on]"];

        // Act: check both
        var lf = Check(Yaml.Lines(lines));
        var crlf = Check(Yaml.LinesCrlf(lines));

        // Assert: the findings are the same
        Assert.Equal(3, lf.Count);
        Assert.Equal(lf, crlf);
    }

    /// <summary>
    ///     Validates that a text without a final line break is checked like one with it.
    /// </summary>
    [Fact]
    public void TruthyRule_Check_NoFinalLineBreak_ReportsLikeWithOne()
    {
        // Arrange: a word at the very end of the text
        var with = Yaml.Lines("a: 1", "b: yes");
        var without = Yaml.LinesWithoutFinalNewline("a: 1", "b: yes");

        // Act: check both
        var withFindings = Check(with);
        var withoutFindings = Check(without);

        // Assert: the same finding
        Assert.Equal([new RuleFinding(2, 4, DefaultMessage)], withFindings);
        Assert.Equal(withFindings, withoutFindings);
    }

    /// <summary>
    ///     Validates that the columns count code points, so that characters outside the Basic Multilingual Plane
    ///     do not shift a finding.
    /// </summary>
    [Fact]
    public void TruthyRule_Check_AstralCharacterBefore_ReportsCodePointColumn()
    {
        // Arrange: an emoji before the word in a flow sequence
        var text = Yaml.Lines("[\U0001F600, yes]");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the column counts the emoji once
        Assert.Equal([new RuleFinding(1, 5, DefaultMessage)], findings);
    }

    /// <summary>
    ///     Validates that every document of a text with several documents is checked.
    /// </summary>
    [Fact]
    public void TruthyRule_Check_SeveralDocuments_ChecksEachOne()
    {
        // Arrange: three documents, the last after an end marker
        var text = Yaml.Lines("---", "a: yes", "---", "b: no", "...", "---", "c: on");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding per document
        Assert.Equal(
            [new RuleFinding(2, 4, DefaultMessage), new RuleFinding(4, 4, DefaultMessage), new RuleFinding(7, 4, DefaultMessage)],
            findings);
    }

    /// <summary>
    ///     Validates that an empty text, and a text with only comments, has nothing to report.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("\n")]
    [InlineData("# yes\n")]
    [InlineData("---\n")]
    public void TruthyRule_Check_NoContent_ReportsNothing(string text)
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
    public void TruthyRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError()
    {
        // Arrange: a first line with a word, and a quoted scalar that is never closed
        var text = Yaml.Lines("a: yes", "b: 'x");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the finding before the error is reported
        Assert.Equal([new RuleFinding(1, 4, DefaultMessage)], findings);
    }

    /// <summary>
    ///     Validates that a failure before any token was settled leaves nothing to check and does not throw.
    /// </summary>
    [Theory]
    [InlineData("'x\n")]
    [InlineData("[yes, 'x\n")]
    public void TruthyRule_Check_FailureBeforeContent_ReportsNothing(string text)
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
    public void TruthyRule_Create_NoOptions_CreatesRuleWithId()
    {
        // Arrange: no options

        // Act: create the rule
        var creation = Create();

        // Assert: a rule with the identifier and no problems
        Assert.Empty(creation.Problems);
        Assert.Equal("truthy", Assert.IsType<TruthyRule>(creation.Rule).Id);
        Assert.Equal("truthy", TruthyRule.Descriptor.Id);
    }

    /// <summary>
    ///     Validates that the defaults allow true and false and check keys.
    /// </summary>
    [Fact]
    public void TruthyRule_Check_NoOptions_UsesDefaults()
    {
        // Arrange: the allowed words as keys and values, and words that are not allowed as keys
        var allowed = Yaml.Lines("true: false", "false: true");
        var notAllowed = Yaml.Lines("yes: 1");

        // Act: check both with the defaults
        var allowedFindings = Check(allowed);
        var notAllowedFindings = Check(notAllowed);

        // Assert: the allowed words pass and a word that is not allowed is reported as a key
        Assert.Empty(allowedFindings);
        Assert.Equal([new RuleFinding(1, 1, DefaultMessage)], notAllowedFindings);
    }

    /// <summary>
    ///     Validates that a value of <c>allowed-values</c> that is not a list of the 18 words is reported with the
    ///     option name and that no rule is created.
    /// </summary>
    [Theory]
    [InlineData("boolean")]
    [InlineData("integer")]
    [InlineData("text")]
    [InlineData("unknown-word")]
    [InlineData("wrong-case")]
    [InlineData("blank")]
    [InlineData("abbreviation")]
    public void TruthyRule_Create_AllowedValuesInvalid_ReportsOptionProblem(string kind)
    {
        // Arrange: a value that is not a list of the words
        OptionValue value = kind switch
        {
            "boolean" => OptionValue.Boolean(true),
            "integer" => OptionValue.Integer(1),
            "text" => OptionValue.Text("true"),
            "unknown-word" => OptionValue.List(["true", "maybe"]),
            "wrong-case" => OptionValue.List(["tRUE"]),
            "blank" => OptionValue.List([" true"]),
            _ => OptionValue.List(["y"])
        };

        // Act: create the rule
        var creation = Create(("allowed-values", value));

        // Assert: no rule, and one problem that names the option and the accepted words
        Assert.Null(creation.Rule);
        var problem = Assert.Single(creation.Problems);
        Assert.Equal("allowed-values", problem.OptionName);
        Assert.Equal(
            $"option \"allowed-values\" must be a list of values from: {string.Join(", ", AllWords)}",
            problem.Message);
    }

    /// <summary>
    ///     Validates that every one of the 18 words, and the empty list, is accepted for <c>allowed-values</c>.
    /// </summary>
    [Fact]
    public void TruthyRule_Create_AllowedValuesValid_CreatesRule()
    {
        // Arrange: the empty list, one list of all the words, and a list with a repeated word

        // Act: create the rules
        var creations = new[]
        {
            Create(("allowed-values", OptionValue.List([]))),
            Create(("allowed-values", OptionValue.List(AllWords))),
            Create(("allowed-values", OptionValue.List(["on", "on"])))
        };

        // Assert: all are created without problems
        Assert.All(creations, creation => Assert.Empty(creation.Problems));
        Assert.All(creations, creation => Assert.NotNull(creation.Rule));
    }

    /// <summary>
    ///     Validates that a value of <c>check-keys</c> that is not a boolean is reported with the option name and
    ///     that no rule is created.
    /// </summary>
    [Theory]
    [InlineData("integer")]
    [InlineData("text")]
    [InlineData("quoted")]
    [InlineData("list")]
    public void TruthyRule_Create_CheckKeysOfWrongKind_ReportsOptionProblem(string kind)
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
        var creation = Create(("check-keys", value));

        // Assert: no rule, and one problem that names the option and what is accepted
        Assert.Null(creation.Rule);
        var problem = Assert.Single(creation.Problems);
        Assert.Equal("check-keys", problem.OptionName);
        Assert.Equal("option \"check-keys\" must be true or false", problem.Message);
    }

    /// <summary>
    ///     Validates that an unknown option is reported together with an invalid one.
    /// </summary>
    [Fact]
    public void TruthyRule_Create_UnknownAndInvalidOptions_AreReportedTogether()
    {
        // Arrange: an unknown option and an invalid value
        var creation = Create(("allowed", OptionValue.List(["true"])), ("check-keys", OptionValue.Integer(1)));

        // Act and assert: no rule, and both options are named
        Assert.Null(creation.Rule);
        Assert.Equal(["allowed", "check-keys"], creation.Problems.Select(p => p.OptionName).Order(StringComparer.Ordinal));
        Assert.Contains(
            "the allowed options are: allowed-values, check-keys",
            creation.Problems.First(p => p.OptionName == "allowed").Message);
    }

    /// <summary>
    ///     Validates that a null document is rejected when the rule is called, not when the findings are read.
    /// </summary>
    [Fact]
    public void TruthyRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: a rule with the defaults
        var rule = CreateRule();

        // Act and assert: both calls throw without enumerating the result
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Check(null!)).ParamName);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.FindValues(null!)).ParamName);
    }

    /// <summary>
    ///     Validates that each finding has the exact span of the scalar and the canonical replacement of a fix.
    /// </summary>
    [Theory]
    [InlineData("a: yes\n", 3, 6, "true")]
    [InlineData("a: No\n", 3, 5, "false")]
    [InlineData("a: ON\n", 3, 5, "true")]
    [InlineData("a: Off\n", 3, 6, "false")]
    [InlineData("on: x\n", 0, 2, "true")]
    [InlineData("- {off: [Yes]}\n", 3, 6, "false")]
    public void TruthyRule_Analyze_Finding_HasSpanAndReplacement(string text, int start, int end, string replacement)
    {
        // Arrange: a document with one word that is not allowed

        // Act: analyze with the defaults
        var findings = CreateRule().FindValues(SourceDocument.Create(text)).ToList();

        // Assert: the first finding carries the span of the word and its replacement
        Assert.Equal(new ValueEdit(start, end, replacement), findings[0].Edit);
    }

    /// <summary>
    ///     Validates that the replacement is the first allowed word with the same meaning, and the tagged boolean
    ///     when no allowed word has that meaning.
    /// </summary>
    [Theory]
    [InlineData("a: true", "yes,no", "yes")]
    [InlineData("a: FALSE", "yes,no", "no")]
    [InlineData("a: yes", "True,FALSE", "True")]
    [InlineData("a: off", "True,FALSE", "FALSE")]
    [InlineData("a: Yes", "on,off", "on")]
    [InlineData("a: Yes", "ON,No", "ON")]
    [InlineData("a: yes", "", "!!bool true")]
    [InlineData("a: no", "", "!!bool false")]
    [InlineData("a: no", "on", "!!bool false")]
    [InlineData("a: on", "false,no", "!!bool true")]
    public void TruthyRule_Analyze_Replacement_IsFirstAllowedWordOfSameMeaning(string line, string allowedWords, string replacement)
    {
        // Arrange: a word that is not allowed, and the allowed words
        var allowed = allowedWords.Length == 0 ? [] : allowedWords.Split(',');
        var text = Yaml.Lines(line);

        // Act: analyze with the allowed words
        var findings = CreateRule(allowed).FindValues(SourceDocument.Create(text)).ToList();

        // Assert: the replacement has the same meaning and is allowed, or the tagged boolean
        Assert.Equal(replacement, Assert.Single(findings).Edit!.Value.Replacement);
    }

    /// <summary>
    ///     Validates that in a YAML 1.2 document only the spellings of true and false are candidates.
    /// </summary>
    [Fact]
    public void TruthyRule_Analyze_Yaml12Document_ReplacesOnlyWithTrueFalseSpellings()
    {
        // Arrange: a declared document where only yes and no are allowed, and one where True is not allowed
        var yesNo = Yaml.Lines("%YAML 1.2", "---", "a: True");
        var plain = Yaml.Lines("%YAML 1.2", "---", "a: TRUE", "b: False");

        // Act: analyze both
        var yesNoFindings = CreateRule(["yes", "no"]).FindValues(SourceDocument.Create(yesNo)).ToList();
        var plainFindings = CreateRule(["true", "false"]).FindValues(SourceDocument.Create(plain)).ToList();

        // Assert: no allowed word keeps the meaning in YAML 1.2, so the tagged boolean is used; and the other
        // spellings are replaced by the allowed ones
        Assert.Equal("!!bool true", Assert.Single(yesNoFindings).Edit!.Value.Replacement);
        Assert.Equal(["true", "false"], plainFindings.Select(f => f.Edit!.Value.Replacement));
    }

    /// <summary>
    ///     Validates that the findings of the analysis are those of the check, and that applying all edits leaves a
    ///     text without a finding.
    /// </summary>
    /// <param name="allowedWords">The allowed words, separated by commas; empty for none.</param>
    [Theory]
    [InlineData("true,false")]
    [InlineData("yes,no")]
    [InlineData("")]
    [InlineData("on,off")]
    public void TruthyRule_Analyze_ApplyingEdits_LeavesNoFinding(string allowedWords)
    {
        // Arrange: a document with words in keys, values, flow collections, and a comment
        var allowed = allowedWords.Length == 0 ? [] : allowedWords.Split(',');
        var text = Yaml.Lines("yes: No # on", "list: [On, off, TRUE]", "? Off", ": &a False", "x: *a");
        var rule = CreateRule(allowed);
        var document = SourceDocument.Create(text);

        // Act: analyze, apply the edits, and check the edited text
        var findings = rule.FindValues(document).ToList();
        var edited = Apply(text, findings.Select(f => f.Edit!.Value));
        var remaining = rule.Check(SourceDocument.Create(edited)).ToList();

        // Assert: the analysis reports the findings of the check, and the edited text has none
        Assert.Equal(rule.Check(document), findings.Select(f => f.Finding));
        Assert.NotEmpty(findings);
        Assert.Empty(remaining);
    }

    /// <summary>
    ///     Validates that the fix writes the canonical boolean that has the meaning that the document has today,
    ///     keeps everything else, and leaves the data unchanged.
    /// </summary>
    [Theory]
    [InlineData("a: yes\n", "a: true\n")]
    [InlineData("a: No\n", "a: false\n")]
    [InlineData("a: ON\n", "a: true\n")]
    [InlineData("a: off # c\n", "a: false # c\n")]
    [InlineData("yes: 1\n", "true: 1\n")]
    [InlineData("a: [yes, no]\n", "a: [true, false]\n")]
    [InlineData("- {a: On, b: Off}\n", "- {a: true, b: false}\n")]
    [InlineData("a: yes\r\nb: no\r\n", "a: true\r\nb: false\r\n")]
    [InlineData("a: yes\n---\nb: no\n", "a: true\n---\nb: false\n")]
    [InlineData("a: yes", "a: true")]
    [InlineData("a: 'yes'\nb: \"no\"\nc: !!str on\nd: |\n  yes\n# yes\n", "a: 'yes'\nb: \"no\"\nc: !!str on\nd: |\n  yes\n# yes\n")]
    [InlineData("a: true\nb: false\n", "a: true\nb: false\n")]
    [InlineData("a: [yes\n", "a: [yes\n")]
    [InlineData("", "")]
    public void TruthyRule_Fix_Words_AreReplacedByCanonicalBooleans(string text, string expected)
    {
        // Arrange: plain words in values, keys, flow collections, and several documents

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(text, "truthy");

        // Assert: the words are replaced, nothing else changed, and nothing was refused
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RefusedFixes);
    }

    /// <summary>
    ///     Validates that the fix honors the allowed words and the check of keys: the replacement is the first
    ///     allowed word with the same meaning, or the tagged boolean when no allowed word has it.
    /// </summary>
    [Theory]
    [InlineData("a: true\nb: false\n", "yes,no", true, "a: yes\nb: no\n")]
    [InlineData("a: yes\nb: Off\n", "on,off", true, "a: on\nb: off\n")]
    [InlineData("a: yes\n", "", true, "a: !!bool true\n")]
    [InlineData("a: true\nb: No\n", "", true, "a: !!bool true\nb: !!bool false\n")]
    [InlineData("yes: yes\n", "true,false", false, "yes: true\n")]
    [InlineData("yes: yes\n", "true,false", true, "true: true\n")]
    public void TruthyRule_Fix_Options_AreHonored(string text, string allowed, bool checkKeys, string expected)
    {
        // Arrange: the allowed words as a list

        // Act: fix with the options
        var words = allowed.Length == 0 ? Array.Empty<string>() : allowed.Split(',');
        var fixedFile = FixSupport.FixOnly(text, "truthy", ("allowed-values", OptionValue.List(words)), RuleFixing.Bool("check-keys", checkKeys));

        // Assert: the expected text, with no problem left
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates the contract of the rule as a fixable rule: it is fully fixable, but only with the unsafe fixes, in
    ///     the content phase, and declares that the YAML 1.2 values may differ.
    /// </summary>
    [Fact]
    public void TruthyRule_Analyze_Contract_FullFixabilityUnsafeContentPhaseAndYaml12ValuesRelaxation()
    {
        // Arrange: the rule created with the defaults
        var rule = RuleFixing.Create(TruthyRule.Descriptor);

        // Act and assert: the catalog and the rule agree, and the arguments are validated
        Assert.Equal(RuleFixability.Full, RuleCatalog.GetFixability("truthy"));
        Assert.Equal(FixSafety.Unsafe, RuleCatalog.GetFixSafety("truthy"));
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
    public void TruthyRule_Analyze_Finding_HasTheReplacementOfTheScalarAsItsEdit()
    {
        // Arrange: one forbidden word

        // Act: analyze with the defaults
        var fix = Assert.Single(RuleFixing.Analyze(TruthyRule.Descriptor, "a: yes\n"));

        // Assert: one edit that replaces the word
        Assert.Equal([TextEdit.Replace(3, 6, "true")], fix.Edits);
    }
}
