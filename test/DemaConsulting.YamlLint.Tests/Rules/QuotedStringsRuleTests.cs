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
///     Unit tests for <see cref="QuotedStringsRule"/>, <see cref="QuotingDecision"/>, and <see cref="QuotingIssue"/>.
/// </summary>
/// <remarks>
///     The expected findings are the output of yamllint 1.38 for the same texts and options. Directive comments are
///     applied by the linting engine, not by the rule; the engine tests cover them.
/// </remarks>
public class QuotedStringsRuleTests
{
    /// <summary>
    ///     The message for a string value that is not quoted with the default kind of quotes.
    /// </summary>
    private const string NotQuotedAny = "string value is not quoted with any quotes";

    /// <summary>
    ///     Creates the rule from the given options.
    /// </summary>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The creation result.</returns>
    private static RuleCreation Create(params (string Name, OptionValue Value)[] options) =>
        QuotedStringsRule.Descriptor.Create(options.ToDictionary(o => o.Name, o => o.Value));

    /// <summary>
    ///     Creates the rule from the options of a configuration written as a dictionary of readable values.
    /// </summary>
    /// <param name="options">The options; values are booleans, text, or arrays of text.</param>
    /// <returns>The rule.</returns>
    private static QuotedStringsRule CreateRule(params (string Name, object Value)[] options)
    {
        var values = options.Select(o => (o.Name, Value: o.Value switch
        {
            bool flag => OptionValue.Boolean(flag),
            string text => OptionValue.Text(text),
            string[] list => OptionValue.List(list),
            _ => throw new NotSupportedException("Unsupported option value.")
        }));
        return (QuotedStringsRule)Create([.. values]).Rule!;
    }

    /// <summary>
    ///     Checks a text with a rule created from the given options.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="options">The options.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string text, params (string Name, object Value)[] options) =>
        [.. CreateRule(options).Check(SourceDocument.Create(text))];

    /// <summary>
    ///     Builds a finding.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="column">The column.</param>
    /// <param name="message">The message.</param>
    /// <returns>The finding.</returns>
    private static RuleFinding At(int line, int column, string message) => new(line, column, message);

    /// <summary>
    ///     Validates that, by default, a plain string is reported at its first character and a quoted one is not.
    /// </summary>
    [Theory]
    [InlineData("a: foo\n", 1, 4)]
    [InlineData("- foo\n", 1, 3)]
    [InlineData("{k: v}\n", 1, 5)]
    [InlineData("[a, \"b\"]\n", 1, 2)]
    [InlineData("a: !x foo\n", 1, 7)]
    [InlineData("a: foo # c\n", 1, 4)]
    [InlineData("a: foo\r\n", 1, 4)]
    [InlineData("a: foo", 1, 4)]
    [InlineData("a: \U0001F600 x\n", 1, 4)]
    [InlineData("%YAML 1.1\n---\na: foo\n", 3, 4)]
    public void QuotedStringsRule_Check_PlainString_ReportsAtTheString(string text, int line, int column)
    {
        // Arrange: a text with one plain string value

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding at the first character of the string
        Assert.Equal([At(line, column, NotQuotedAny)], findings);
    }

    /// <summary>
    ///     Validates that strings that are quoted, and values that are not strings or are not checked, are not
    ///     reported by default.
    /// </summary>
    [Theory]
    [InlineData("a: \"foo\"\n")]
    [InlineData("a: 'foo'\n")]
    [InlineData("- 'foo'\n")]
    [InlineData("a: 12\n")]
    [InlineData("a: true\n")]
    [InlineData("a: ~\n")]
    [InlineData("a:\n")]
    [InlineData("a: ''\n")]
    [InlineData("a: !!str foo\n")]
    [InlineData("a: &b foo\n")]
    [InlineData("a: |\n  text\n")]
    [InlineData("a: >\n  text\n")]
    [InlineData("foo\n")]
    [InlineData("--- foo\n")]
    [InlineData("a: 'x # y'\n")]
    [InlineData("a: 'x\n")]
    [InlineData("")]
    [InlineData("# only a comment\n")]
    public void QuotedStringsRule_Check_QuotedOrUncheckedValue_ReportsNothing(string text)
    {
        // Arrange: a text whose values are quoted, are not strings, or are never checked

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that every plain string of a text is reported, in flow and block collections and in documents.
    /// </summary>
    [Fact]
    public void QuotedStringsRule_Check_SeveralStrings_ReportsEachInOrder()
    {
        // Arrange: strings in a flow sequence and in a second document
        var text = Yaml.Lines("a: [x, y]", "---", "b: bar");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: all three strings, in document order
        Assert.Equal([At(1, 5, NotQuotedAny), At(1, 8, NotQuotedAny), At(3, 4, NotQuotedAny)], findings);
    }

    /// <summary>
    ///     Validates that the quote type <c>single</c> or <c>double</c> requires that kind of quotes.
    /// </summary>
    [Theory]
    [InlineData("single", "a: foo\n", true)]
    [InlineData("single", "a: \"foo\"\n", true)]
    [InlineData("single", "a: 'foo'\n", false)]
    [InlineData("double", "a: foo\n", true)]
    [InlineData("double", "a: 'foo'\n", true)]
    [InlineData("double", "a: \"foo\"\n", false)]
    [InlineData("any", "a: 'foo'\n", false)]
    [InlineData("any", "a: \"foo\"\n", false)]
    public void QuotedStringsRule_Check_QuoteType_RequiresThatKindOfQuotes(string quoteType, string text, bool reported)
    {
        // Arrange: a string with each kind of quotes, or none

        // Act: check with the quote type
        var findings = Check(text, ("quote-type", quoteType));

        // Assert: the message names the quote type, and only a mismatch is reported
        var expected = reported ? [At(1, 4, $"string value is not quoted with {quoteType} quotes")] : Array.Empty<RuleFinding>();
        Assert.Equal(expected, findings);
    }

    /// <summary>
    ///     Validates that the quote type <c>consistent</c> accepts the kind of quotes of the first quoted string only.
    /// </summary>
    [Theory]
    [InlineData("a: 'x'\nb: \"y\"\n", 2)]
    [InlineData("a: \"x\"\nb: 'y'\n", 2)]
    [InlineData("a: foo\nb: 'y'\n", 1)]
    [InlineData("a: 1\nb: \"x\"\nc: 'y'\n", 3)]
    [InlineData("a: \"x\"\n---\nb: 'y'\n", 3)]
    public void QuotedStringsRule_Check_QuoteTypeConsistent_ReportsAfterTheFirstQuotedString(string text, int line)
    {
        // Arrange: a text with two kinds of quotes, or a plain string

        // Act: check with the quote type consistent
        var findings = Check(text, ("quote-type", "consistent"));

        // Assert: one finding, for the string that does not match the first quoted one, or for the plain string
        Assert.Equal([At(line, 4, "string value is not quoted with consistent quotes")], findings);
    }

    /// <summary>
    ///     Validates that strings with the same kind of quotes are consistent.
    /// </summary>
    [Fact]
    public void QuotedStringsRule_Check_QuoteTypeConsistent_SameQuotes_ReportsNothing()
    {
        // Arrange: two strings with single quotes
        var text = Yaml.Lines("a: 'x'", "b: 'y'");

        // Act: check with the quote type consistent
        var findings = Check(text, ("quote-type", "consistent"));

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that a string with the other kind of quote inside is accepted with the option
    ///     <c>allow-quoted-quotes</c>.
    /// </summary>
    [Theory]
    [InlineData("single", "a: \"it's\"\n", false)]
    [InlineData("single", "a: \"foo\"\n", true)]
    [InlineData("single", "a: \"say \\\"hi\\\"\"\n", true)]
    [InlineData("single", "a: 'x'\n", false)]
    [InlineData("single", "a: foo\n", true)]
    [InlineData("double", "a: 'it\"s'\n", false)]
    [InlineData("double", "a: 'foo'\n", true)]
    [InlineData("double", "a: 'it''s'\n", true)]
    public void QuotedStringsRule_Check_AllowQuotedQuotes_AcceptsTheOtherQuotesForAStringThatHoldsTheAllowedQuote(
        string quoteType,
        string text,
        bool reported)
    {
        // Arrange: strings that hold a quote, and strings that do not

        // Act: check with the option on
        var findings = Check(text, ("quote-type", quoteType), ("allow-quoted-quotes", true));

        // Assert: only the strings that do not hold the allowed quote are reported
        var expected = reported ? [At(1, 4, $"string value is not quoted with {quoteType} quotes")] : Array.Empty<RuleFinding>();
        Assert.Equal(expected, findings);
    }

    /// <summary>
    ///     Validates that the other kind of quotes is reported when the option <c>allow-quoted-quotes</c> is off.
    /// </summary>
    [Fact]
    public void QuotedStringsRule_Check_AllowQuotedQuotesOff_ReportsTheOtherQuotes()
    {
        // Arrange: a string with double quotes that holds a single quote
        var text = Yaml.Lines("a: \"it's\"");

        // Act: check with single quotes required
        var findings = Check(text, ("quote-type", "single"));

        // Assert: the string is reported
        Assert.Equal([At(1, 4, "string value is not quoted with single quotes")], findings);
    }

    /// <summary>
    ///     Validates that the option <c>allow-quoted-quotes</c> keeps the first quoted string as the one that the
    ///     others must match for <c>consistent</c>.
    /// </summary>
    [Theory]
    [InlineData("a: 'x'\nb: \"it's\"\n", 0)]
    [InlineData("a: \"it's\"\nb: 'x'\n", 1)]
    [InlineData("a: \"it's\"\nb: \"x\"\n", 0)]
    public void QuotedStringsRule_Check_ConsistentWithQuotedQuotes_TheFirstQuotedStringSetsTheType(string text, int count)
    {
        // Arrange: strings whose first quoted string sets the type, with or without a quote inside

        // Act: check with the quote type consistent and the option on
        var findings = Check(text, ("quote-type", "consistent"), ("allow-quoted-quotes", true));

        // Assert: a string of the other kind of quotes is reported unless it holds a quote
        Assert.Equal(count, findings.Count);
    }

    /// <summary>
    ///     Validates that with <c>required: false</c> quotes are optional but must be of the allowed kind.
    /// </summary>
    [Theory]
    [InlineData("a: foo\n")]
    [InlineData("a: 'foo'\n")]
    [InlineData("a: \"foo\"\n")]
    public void QuotedStringsRule_Check_RequiredFalse_QuotesAreOptional(string text)
    {
        // Arrange: a string with each kind of quotes, or none

        // Act: check with quotes not required
        var findings = Check(text, ("required", false));

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that with <c>required: false</c> a quoted string must have the allowed kind of quotes.
    /// </summary>
    [Theory]
    [InlineData("a: foo\n", false)]
    [InlineData("a: 'foo'\n", true)]
    [InlineData("a: \"foo\"\n", false)]
    [InlineData("a: 'it\"s'\n", true)]
    public void QuotedStringsRule_Check_RequiredFalseWithQuoteType_ReportsOtherQuotes(string text, bool reported)
    {
        // Arrange: strings with each kind of quotes, or none

        // Act: check with quotes optional and double quotes allowed
        var findings = Check(text, ("required", false), ("quote-type", "double"));

        // Assert: only a string with single quotes is reported
        var expected = reported ? [At(1, 4, "string value is not quoted with double quotes")] : Array.Empty<RuleFinding>();
        Assert.Equal(expected, findings);
    }

    /// <summary>
    ///     Validates that a plain string that a pattern of <c>extra-required</c> matches is reported.
    /// </summary>
    [Theory]
    [InlineData("a: http://x\n", true)]
    [InlineData("a: \"http://x\"\n", false)]
    [InlineData("a: ax\n", true)]
    [InlineData("a: foo\n", false)]
    [InlineData("a: 'ax'\n", false)]
    [InlineData("a: 12x\n", true)]
    public void QuotedStringsRule_Check_ExtraRequired_ReportsPlainStringsThatMatch(string text, bool reported)
    {
        // Arrange: strings that the patterns match or do not match, quoted or plain

        // Act: check with quotes optional and two patterns
        var findings = Check(text, ("required", false), ("extra-required", new[] { "^http", "x$" }));

        // Assert: only a plain string that matches is reported
        var expected = reported ? [At(1, 4, "string value is not quoted")] : Array.Empty<RuleFinding>();
        Assert.Equal(expected, findings);
    }

    /// <summary>
    ///     Validates that <c>required: only-when-needed</c> reports quotes around a string that does not need them.
    /// </summary>
    [Theory]
    [InlineData("a: 'foo'\n", 1, 4)]
    [InlineData("a: \"foo\"\n", 1, 4)]
    [InlineData("a: 'x y'\n", 1, 4)]
    [InlineData("- 'x'\n", 1, 3)]
    [InlineData("[ 'a', \"b,c\" ]\n", 1, 3)]
    [InlineData("{k: 'v', l: 'a,b'}\n", 1, 5)]
    [InlineData("a: !x 'x'\n", 1, 7)]
    [InlineData("a: 'x\n  y'\n", 1, 4)]
    public void QuotedStringsRule_Check_OnlyWhenNeeded_ReportsRedundantQuotes(string text, int line, int column)
    {
        // Arrange: a string with quotes that it does not need

        // Act: check with quotes only when needed
        var findings = Check(text, ("required", "only-when-needed"));

        // Assert: one finding at the first character of the string
        Assert.Equal([At(line, column, "string value is redundantly quoted with any quotes")], findings);
    }

    /// <summary>
    ///     Validates that <c>required: only-when-needed</c> accepts plain strings and quotes that are needed.
    /// </summary>
    [Theory]
    [InlineData("a: foo\n")]
    [InlineData("a: '123'\n")]
    [InlineData("a: 'true'\n")]
    [InlineData("a: '# c'\n")]
    [InlineData("a: '[1, 2]'\n")]
    [InlineData("a: '{a: 1}'\n")]
    [InlineData("a: ''\n")]
    [InlineData("a: ' x'\n")]
    [InlineData("a: 'a: b'\n")]
    [InlineData("a: \"line\\n\"\n")]
    [InlineData("a: !!str 'x'\n")]
    [InlineData("a: &b 'x'\n")]
    public void QuotedStringsRule_Check_OnlyWhenNeeded_NeededQuotesOrPlain_ReportNothing(string text)
    {
        // Arrange: strings that need their quotes, plain strings, and values that are not checked

        // Act: check with quotes only when needed
        var findings = Check(text, ("required", "only-when-needed"));

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that, with <c>only-when-needed</c>, a string that needs quotes must still have the allowed kind
    ///     of quotes, and redundant quotes are reported with the quote type.
    /// </summary>
    [Theory]
    [InlineData("a: foo\n", 0, "")]
    [InlineData("a: 'foo'\n", 1, "string value is redundantly quoted with single quotes")]
    [InlineData("a: \"foo\"\n", 1, "string value is redundantly quoted with single quotes")]
    [InlineData("a: \"12\"\n", 1, "string value is not quoted with single quotes")]
    [InlineData("a: '12'\n", 0, "")]
    [InlineData("a: 'it''s'\n", 1, "string value is redundantly quoted with single quotes")]
    public void QuotedStringsRule_Check_OnlyWhenNeededWithQuoteType_ReportsRedundantAndWrongQuotes(
        string text,
        int count,
        string message)
    {
        // Arrange: strings with and without quotes, needed or not

        // Act: check with quotes only when needed, and single quotes
        var findings = Check(text, ("required", "only-when-needed"), ("quote-type", "single"));

        // Assert: redundant quotes and quotes of the wrong kind are reported
        Assert.Equal(count == 0 ? [] : [At(1, 4, message)], findings);
    }

    /// <summary>
    ///     Validates that, with <c>only-when-needed</c>, patterns of <c>extra-required</c> and <c>extra-allowed</c> keep
    ///     the quotes of the strings that they match, and <c>extra-required</c> requires quotes.
    /// </summary>
    [Theory]
    [InlineData("a: 'xa'\n", 0, "")]
    [InlineData("a: xa\n", 1, "string value is not quoted")]
    [InlineData("a: 'ya'\n", 0, "")]
    [InlineData("a: ya\n", 0, "")]
    [InlineData("a: 'za'\n", 1, "string value is redundantly quoted with any quotes")]
    [InlineData("a: za\n", 0, "")]
    public void QuotedStringsRule_Check_OnlyWhenNeededWithExtraPatterns_FollowThePatterns(string text, int count, string message)
    {
        // Arrange: strings that the required pattern matches, that the allowed pattern matches, and that neither matches

        // Act: check with quotes only when needed and both patterns
        var findings = Check(
            text,
            ("required", "only-when-needed"),
            ("extra-required", new[] { "^x" }),
            ("extra-allowed", new[] { "^y" }));

        // Assert: quotes are redundant only for a string that neither pattern matches
        Assert.Equal(count == 0 ? [] : [At(1, 4, message)], findings);
    }

    /// <summary>
    ///     Validates that a string that the allowed pattern matches keeps its quotes and another one is reported.
    /// </summary>
    [Fact]
    public void QuotedStringsRule_Check_OnlyWhenNeededWithExtraAllowed_ReportsOnlyTheOthers()
    {
        // Arrange: two quoted strings, one of which the pattern matches
        var text = Yaml.Lines("a: 'ya'", "b: 'za'");

        // Act: check with quotes only when needed and the allowed pattern
        var findings = Check(text, ("required", "only-when-needed"), ("extra-allowed", new[] { "^y" }));

        // Assert: only the second string is reported
        Assert.Equal([At(2, 4, "string value is redundantly quoted with any quotes")], findings);
    }

    /// <summary>
    ///     Validates that, with <c>only-when-needed</c>, the quote type <c>consistent</c> does not take the quotes of a
    ///     redundantly quoted string as the first quotes.
    /// </summary>
    [Fact]
    public void QuotedStringsRule_Check_OnlyWhenNeededConsistent_RedundantQuotesDoNotSetTheType()
    {
        // Arrange: a redundantly quoted string, then a string that needs single quotes, then one that needs double
        var text = Yaml.Lines("a: \"x\"", "b: '13'", "c: \"14\"");

        // Act: check
        var findings = Check(text, ("required", "only-when-needed"), ("quote-type", "consistent"));

        // Assert: the first is redundant, and the third differs from the second
        Assert.Equal(
            [
                At(1, 4, "string value is redundantly quoted with consistent quotes"),
                At(3, 4, "string value is not quoted with consistent quotes")
            ],
            findings);
    }

    /// <summary>
    ///     Validates that keys are not checked by default, and are checked with <c>check-keys</c>.
    /// </summary>
    [Theory]
    [InlineData("a: 1\n", 1, 1, "string key is not quoted with any quotes")]
    [InlineData("? a\n: 1\n", 1, 3, "string key is not quoted with any quotes")]
    [InlineData("{a: 1, 'b': 2}\n", 1, 2, "string key is not quoted with any quotes")]
    [InlineData("!x a: 1\n", 1, 4, "string value is not quoted with any quotes")]
    [InlineData("1: x\n", 1, 4, "string value is not quoted with any quotes")]
    [InlineData("true: x\n", 1, 7, "string value is not quoted with any quotes")]
    [InlineData("? [a]\n: 1\n", 1, 4, "string value is not quoted with any quotes")]
    public void QuotedStringsRule_Check_CheckKeys_ReportsKeysThatAreStrings(string text, int line, int column, string message)
    {
        // Arrange: a text with a plain key, or a key that is not a string, or a key with a tag

        // Act: check with keys checked, and by default
        var withKeys = Check(text, ("check-keys", true));
        var byDefault = Check(text);

        // Assert: the key is reported only with the option, a tagged key is checked as a value, and the values are
        // reported either way
        Assert.Contains(At(line, column, message), withKeys);
        Assert.DoesNotContain(byDefault, f => f.Message.Contains("string key", StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that keys with quotes or an anchor, and a tag that gives the type, are not reported with
    ///     <c>check-keys</c>.
    /// </summary>
    [Theory]
    [InlineData("'a': 1\n")]
    [InlineData("\"a\": 1\n")]
    [InlineData("!!str a: 1\n")]
    [InlineData("&x a: 1\n")]
    public void QuotedStringsRule_Check_CheckKeys_QuotedOrAnchoredKey_ReportsNothing(string text)
    {
        // Arrange: a quoted key, a key with a type tag, and a key with an anchor

        // Act: check with keys checked
        var findings = Check(text, ("check-keys", true));

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that keys are reported as redundantly quoted when quotes are only allowed where needed.
    /// </summary>
    [Theory]
    [InlineData("'a': 1\n", 1, 1)]
    [InlineData("'a b': 1\n", 1, 1)]
    [InlineData("{'a': 1}\n", 1, 2)]
    public void QuotedStringsRule_Check_CheckKeysOnlyWhenNeeded_ReportsRedundantlyQuotedKeys(string text, int line, int column)
    {
        // Arrange: a key with quotes that it does not need

        // Act: check with keys and quotes only when needed
        var findings = Check(text, ("check-keys", true), ("required", "only-when-needed"));

        // Assert: the key is reported as redundantly quoted
        Assert.Equal([At(line, column, "string key is redundantly quoted with any quotes")], findings);
    }

    /// <summary>
    ///     Validates that keys that need quotes are not reported as redundantly quoted.
    /// </summary>
    [Theory]
    [InlineData("'a: b': 1\n")]
    [InlineData("\"1\": x\n")]
    public void QuotedStringsRule_Check_CheckKeysOnlyWhenNeeded_NeededQuotesOnKey_ReportNothing(string text)
    {
        // Arrange: a key that needs its quotes, and a number as text

        // Act: check with keys and quotes only when needed
        var findings = Check(text, ("check-keys", true), ("required", "only-when-needed"));

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the key patterns apply to keys.
    /// </summary>
    [Theory]
    [InlineData("a: 1\n", 1)]
    [InlineData("ab: 1\n", 1)]
    [InlineData("c: 1\n", 0)]
    public void QuotedStringsRule_Check_CheckKeysWithExtraRequired_ReportsKeysThatMatch(string text, int count)
    {
        // Arrange: keys that a pattern matches, or not

        // Act: check with keys checked, quotes optional, and a pattern
        var findings = Check(text, ("check-keys", true), ("required", false), ("extra-required", new[] { "^a" }));

        // Assert: a key that matches is reported
        Assert.Equal(count == 0 ? [] : [At(1, 1, "string key is not quoted")], findings);
    }

    /// <summary>
    ///     Validates that carriage return line feed endings give the same findings as line feed endings.
    /// </summary>
    [Fact]
    public void QuotedStringsRule_Check_CrlfAndLf_GiveSameFindings()
    {
        // Arrange: the same document with both line endings
        var lf = Yaml.Lines("a: foo", "b: 'bar'");
        var crlf = Yaml.LinesCrlf("a: foo", "b: 'bar'");

        // Act: check both
        var lfFindings = Check(lf);
        var crlfFindings = Check(crlf);

        // Assert: the findings are equal
        Assert.Equal([At(1, 4, NotQuotedAny)], lfFindings);
        Assert.Equal(lfFindings, crlfFindings);
    }

    /// <summary>
    ///     Validates that the column counts code points, so that an astral character does not shift a finding.
    /// </summary>
    [Fact]
    public void QuotedStringsRule_Check_AstralCharacterBeforeString_ReportsCodePointColumn()
    {
        // Arrange: a flow mapping whose key holds an astral character, followed by a plain string
        const string text = "{\U0001F600: 1, k: v}\n";

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the column of the string counts the astral character as one
        Assert.Equal([At(1, 11, NotQuotedAny)], findings);
    }

    /// <summary>
    ///     Validates that a text with a syntax error is checked up to the error.
    /// </summary>
    [Theory]
    [InlineData("a: foo\nb: [\n", 1)]
    [InlineData("a: foo\nb: 'x\n", 1)]
    [InlineData("a: foo\nb: bar\nc: 'x\n", 2)]
    public void QuotedStringsRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError(string text, int count)
    {
        // Arrange: a text whose scanner fails after the first strings

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the strings before the error are reported
        Assert.Equal(count, findings.Count);
        Assert.Equal(At(1, 4, NotQuotedAny), findings[0]);
    }

    /// <summary>
    ///     Validates that a failure before any token was settled leaves nothing to check and does not throw.
    /// </summary>
    [Fact]
    public void QuotedStringsRule_Check_FailureBeforeContent_ReportsNothing()
    {
        // Arrange: a text that the scanner rejects at the first character
        const string text = "'";

        // Act: check
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates the data that a fixer needs: the token, the kind of string, the style, and the allowed style.
    /// </summary>
    [Fact]
    public void QuotedStringsRule_FindIssues_PlainAndQuotedStrings_ReturnsDecisions()
    {
        // Arrange: a plain string, a string in the wrong quotes, and a redundantly quoted one in a flow sequence
        var stream = SourceDocument.Create(Yaml.Lines("a: foo", "b: \"bar\"", "c: ['baz']")).Tokens;
        var rule = CreateRule(("quote-type", "single"));

        // Act: find the issues
        var issues = rule.FindIssues(stream);

        // Assert: a plain string and a string in double quotes, both to be single quoted, in flow or not
        Assert.Multiple(
            () => Assert.Equal([QuotingIssue.NotQuoted, QuotingIssue.WrongQuoteType], issues.Select(i => i.Issue)),
            () => Assert.Equal(["foo", "bar"], issues.Select(i => i.Value)),
            () => Assert.Equal([TokenScalarStyle.Plain, TokenScalarStyle.DoubleQuoted], issues.Select(i => i.Style)),
            () => Assert.All(issues, i => Assert.Equal(TokenScalarStyle.SingleQuoted, i.AllowedStyle)),
            () => Assert.All(issues, i => Assert.False(i.IsKey)),
            () => Assert.All(issues, i => Assert.False(i.InFlow)),
            () => Assert.All(issues, i => Assert.Equal(TokenKind.Scalar, stream.Tokens[i.TokenIndex].Kind)));
    }

    /// <summary>
    ///     Validates that a redundantly quoted string has no allowed style, and that keys and flow are marked.
    /// </summary>
    [Fact]
    public void QuotedStringsRule_FindIssues_RedundantQuotesOfKeyInFlow_ReturnsKeyAndFlowFlags()
    {
        // Arrange: a flow mapping with a redundantly quoted key
        var stream = SourceDocument.Create(Yaml.Lines("{'a': 1}")).Tokens;
        var rule = CreateRule(("required", "only-when-needed"), ("check-keys", true));

        // Act: find the issues
        var issues = rule.FindIssues(stream);

        // Assert: one redundantly quoted key in a flow collection, without an allowed style
        var issue = Assert.Single(issues);
        Assert.Multiple(
            () => Assert.Equal(QuotingIssue.RedundantlyQuoted, issue.Issue),
            () => Assert.True(issue.IsKey),
            () => Assert.True(issue.InFlow),
            () => Assert.Null(issue.AllowedStyle),
            () => Assert.Equal("a", issue.Value));
    }

    /// <summary>
    ///     Validates the allowed style that a fixer uses for the kinds of quotes that the option allows.
    /// </summary>
    [Theory]
    [InlineData("any", null)]
    [InlineData("single", "SingleQuoted")]
    [InlineData("double", "DoubleQuoted")]
    [InlineData("consistent", null)]
    public void QuotedStringsRule_FindIssues_QuoteType_GivesTheAllowedStyle(string quoteType, string? expected)
    {
        // Arrange: a plain string and a quote type
        var stream = SourceDocument.Create(Yaml.Lines("a: foo")).Tokens;
        var rule = CreateRule(("quote-type", quoteType));

        // Act: find the issues
        var issues = rule.FindIssues(stream);

        // Assert: the allowed style is the only kind of quotes, or none when any is allowed or none was seen
        Assert.Equal(expected, Assert.Single(issues).AllowedStyle?.ToString());
    }

    /// <summary>
    ///     Validates that, for the quote type <c>consistent</c>, the allowed style is the one of the first quoted string.
    /// </summary>
    [Fact]
    public void QuotedStringsRule_FindIssues_Consistent_GivesTheStyleOfTheFirstQuotedString()
    {
        // Arrange: a string in double quotes, and then a string in single quotes
        var stream = SourceDocument.Create(Yaml.Lines("a: \"x\"", "b: 'y'")).Tokens;
        var rule = CreateRule(("quote-type", "consistent"));

        // Act: find the issues
        var issues = rule.FindIssues(stream);

        // Assert: the second string should have double quotes
        var issue = Assert.Single(issues);
        Assert.Equal(TokenScalarStyle.DoubleQuoted, issue.AllowedStyle);
    }

    /// <summary>
    ///     Validates that the finder rejects a null token view.
    /// </summary>
    [Fact]
    public void QuotedStringsRule_FindIssues_NullStream_ThrowsArgumentNullException()
    {
        // Arrange: the rule
        var rule = CreateRule();

        // Act and assert: a null token view is rejected
        Assert.Throws<ArgumentNullException>(() => rule.FindIssues(null!));
    }

    /// <summary>
    ///     Validates that the rule has its identifier and is created from no options, with the defaults.
    /// </summary>
    [Fact]
    public void QuotedStringsRule_Create_NoOptions_CreatesRuleWithId()
    {
        // Arrange: no options

        // Act: create the rule
        var creation = Create();

        // Assert: a rule with the identifier and the descriptor name, and no problem
        Assert.Multiple(
            () => Assert.Empty(creation.Problems),
            () => Assert.Equal("quoted-strings", creation.Rule!.Id),
            () => Assert.Equal("quoted-strings", QuotedStringsRule.Descriptor.Id));
    }

    /// <summary>
    ///     Validates the defaults: quotes of any kind are required for strings, and keys are not checked.
    /// </summary>
    [Fact]
    public void QuotedStringsRule_Check_NoOptions_UsesDefaults()
    {
        // Arrange: a plain string value and a plain key, and a quoted string of each kind
        var text = Yaml.Lines("a: foo", "b: 'x'", "c: \"y\"");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: only the plain value is reported
        Assert.Equal([At(1, 4, NotQuotedAny)], findings);
    }

    /// <summary>
    ///     Validates that values that are not accepted are reported with the option name.
    /// </summary>
    [Theory]
    [InlineData("quote-type", "triple")]
    [InlineData("quote-type", "Single")]
    [InlineData("required", "yes")]
    [InlineData("required", "true")]
    [InlineData("required", "only-when-needed-")]
    [InlineData("allow-quoted-quotes", "true")]
    [InlineData("check-keys", "false")]
    [InlineData("extra-required", "x")]
    [InlineData("extra-allowed", "x")]
    public void QuotedStringsRule_Create_OptionOfWrongKindOrChoice_ReportsOptionProblem(string name, string text)
    {
        // Arrange: a text value that the option does not accept

        // Act: create the rule
        var creation = Create((name, OptionValue.Text(text)));

        // Assert: no rule, and one problem that names the option
        Assert.Null(creation.Rule);
        Assert.Equal(name, Assert.Single(creation.Problems).OptionName);
    }

    /// <summary>
    ///     Validates that a number is not accepted for the options that take a choice or a boolean.
    /// </summary>
    [Theory]
    [InlineData("quote-type")]
    [InlineData("required")]
    [InlineData("allow-quoted-quotes")]
    [InlineData("check-keys")]
    [InlineData("extra-required")]
    [InlineData("extra-allowed")]
    public void QuotedStringsRule_Create_IntegerOption_ReportsOptionProblem(string name)
    {
        // Arrange: an integer for each option

        // Act: create the rule
        var creation = Create((name, OptionValue.Integer(1)));

        // Assert: no rule, and one problem that names the option
        Assert.Null(creation.Rule);
        Assert.Equal(name, Assert.Single(creation.Problems).OptionName);
    }

    /// <summary>
    ///     Validates that every value of the option <c>quote-type</c> and of <c>required</c> is accepted.
    /// </summary>
    [Fact]
    public void QuotedStringsRule_Create_EveryChoice_IsAccepted()
    {
        // Arrange: every choice of the two options
        var quoteTypes = new[] { "any", "single", "double", "consistent" };

        // Act: create a rule for each
        var results = quoteTypes
            .Select(q => Create(("quote-type", OptionValue.Text(q))))
            .Concat([
                Create(("required", OptionValue.Boolean(true))),
                Create(("required", OptionValue.Boolean(false))),
                Create(("required", OptionValue.Text("only-when-needed")))])
            .ToList();

        // Assert: all are created
        Assert.All(results, creation =>
        {
            Assert.Empty(creation.Problems);
            Assert.NotNull(creation.Rule);
        });
    }

    /// <summary>
    ///     Validates that patterns that the mode cannot use are rejected, naming the option.
    /// </summary>
    [Theory]
    [InlineData("true", "extra-required")]
    [InlineData("true", "extra-allowed")]
    [InlineData("false", "extra-allowed")]
    public void QuotedStringsRule_Create_PatternsThatTheModeCannotUse_ReportsOptionProblem(string required, string option)
    {
        // Arrange: patterns for an option that the chosen mode of required does not allow
        var flag = bool.Parse(required);

        // Act: create the rule
        var creation = Create(("required", OptionValue.Boolean(flag)), (option, OptionValue.List(["x"])));

        // Assert: no rule, and one problem for the option
        Assert.Null(creation.Rule);
        var problem = Assert.Single(creation.Problems);
        Assert.Equal(option, problem.OptionName);
        Assert.Contains($"\"required: {required}\"", problem.Message);
    }

    /// <summary>
    ///     Validates that patterns that the mode can use are accepted, and that empty lists are accepted always.
    /// </summary>
    [Fact]
    public void QuotedStringsRule_Create_PatternsThatTheModeCanUse_AreAccepted()
    {
        // Arrange: the combinations that yamllint allows, and empty lists with required true
        var allowed = new[]
        {
            Create(("required", OptionValue.Boolean(false)), ("extra-required", OptionValue.List(["x"]))),
            Create(("required", OptionValue.Text("only-when-needed")), ("extra-required", OptionValue.List(["x"])), ("extra-allowed", OptionValue.List(["y"]))),
            Create(("extra-required", OptionValue.List([])), ("extra-allowed", OptionValue.List([])))
        };

        // Act and assert: all are created
        Assert.All(allowed, creation => Assert.NotNull(creation.Rule));
    }

    /// <summary>
    ///     Validates that a pattern that is not a valid regular expression is reported with the option name and
    ///     the pattern.
    /// </summary>
    [Theory]
    [InlineData("extra-required", "false")]
    [InlineData("extra-allowed", "only-when-needed")]
    public void QuotedStringsRule_Create_InvalidPattern_ReportsOptionProblem(string option, string required)
    {
        // Arrange: a list that holds an invalid pattern
        var requiredValue = required == "false" ? OptionValue.Boolean(false) : OptionValue.Text(required);

        // Act: create the rule
        var creation = Create(("required", requiredValue), (option, OptionValue.List(["("])));

        // Assert: no rule, and one problem that names the option and quotes the pattern
        Assert.Null(creation.Rule);
        var problem = Assert.Single(creation.Problems);
        Assert.Equal(option, problem.OptionName);
        Assert.Contains("\"(\"", problem.Message);
    }

    /// <summary>
    ///     Validates that every problem is reported together, with an unknown option.
    /// </summary>
    [Fact]
    public void QuotedStringsRule_Create_UnknownAndInvalidOptions_AreReportedTogether()
    {
        // Arrange: an unknown option and two invalid known ones
        // Act: create the rule
        var creation = Create(
            ("other", OptionValue.Boolean(true)),
            ("quote-type", OptionValue.Text("x")),
            ("check-keys", OptionValue.Integer(1)));

        // Assert: all three are reported by name
        Assert.Null(creation.Rule);
        Assert.Equal(["check-keys", "other", "quote-type"], creation.Problems.Select(p => p.OptionName).Order(StringComparer.Ordinal));
    }

    /// <summary>
    ///     Validates that a null document is rejected when the rule is called, not when the findings are read.
    /// </summary>
    [Fact]
    public void QuotedStringsRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: the rule
        var rule = CreateRule();

        // Act and assert: the call throws before the result is enumerated
        Assert.Throws<ArgumentNullException>(() => rule.Check(null!));
    }
}
