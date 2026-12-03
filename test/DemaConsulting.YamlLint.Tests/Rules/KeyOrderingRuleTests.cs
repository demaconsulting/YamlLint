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
///     Unit tests for <see cref="KeyOrderingRule"/>.
/// </summary>
/// <remarks>
///     The expected findings are the output of yamllint 1.38 for the same texts, except where a test says that the
///     rule orders by code point: yamllint on Windows orders characters outside the Basic Multilingual Plane by
///     UTF-16 unit, and the documented order is by code point. Directive comments are applied by the linting
///     engine, not by the rule; the engine tests cover them.
/// </remarks>
public class KeyOrderingRuleTests
{
    /// <summary>
    ///     Creates the rule from the given options.
    /// </summary>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The creation result.</returns>
    private static RuleCreation Create(params (string Name, OptionValue Value)[] options) =>
        KeyOrderingRule.Descriptor.Create(options.ToDictionary(o => o.Name, o => o.Value));

    /// <summary>
    ///     Creates the rule with the given patterns for <c>ignored-keys</c>.
    /// </summary>
    /// <param name="ignored">The patterns, or <see langword="null"/> for the default.</param>
    /// <returns>The rule.</returns>
    private static KeyOrderingRule CreateRule(params string[]? ignored) =>
        (KeyOrderingRule)(ignored is null
            ? Create()
            : Create(("ignored-keys", OptionValue.List(ignored)))).Rule!;

    /// <summary>
    ///     Checks a text with the rule.
    /// </summary>
    /// <param name="text">The text of the document.</param>
    /// <param name="ignored">The patterns for <c>ignored-keys</c>, or <see langword="null"/> for the default.</param>
    /// <returns>The findings.</returns>
    private static List<RuleFinding> Check(string text, params string[]? ignored) =>
        [.. CreateRule(ignored).Check(SourceDocument.Create(text))];

    /// <summary>
    ///     Builds the finding of the rule for a key out of order.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="column">The column.</param>
    /// <param name="key">The key.</param>
    /// <returns>The finding.</returns>
    private static RuleFinding Wrong(int line, int column, string key) =>
        new(line, column, $"wrong ordering of key \"{key}\" in mapping");

    /// <summary>
    ///     Validates that a key that sorts before the key it follows is reported at that key.
    /// </summary>
    [Theory]
    [InlineData("b: 1\na: 2\n", 2, 1, "a")]
    [InlineData("{b: 1, a: 2}\n", 1, 8, "a")]
    [InlineData("a:\n  d: 1\n  c: 2\nb: 1\n", 3, 3, "c")]
    [InlineData("a: 1\nB: 2\n", 2, 1, "B")]
    [InlineData("a: 1\n\"A\": 2\n", 2, 1, "A")]
    [InlineData("é: 1\nz: 2\n", 2, 1, "z")]
    [InlineData("1: x\n2: y\n10: z\n", 3, 1, "10")]
    [InlineData("? b\n: 1\n? a\n: 2\n", 3, 3, "a")]
    [InlineData("b: 1\n# c\na: 2 # d\n", 3, 1, "a")]
    [InlineData("b: \"x # y\"\na: 2\n", 2, 1, "a")]
    [InlineData("%YAML 1.1\n---\nb: 1\na: 2\n", 4, 1, "a")]
    public void KeyOrderingRule_Check_KeyOutOfOrder_ReportsAtTheKey(string text, int line, int column, string key)
    {
        // Arrange: a text with one key that sorts before the key before it

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding at the key
        Assert.Equal([Wrong(line, column, key)], findings);
    }

    /// <summary>
    ///     Validates that a key that is out of order is not the key that later keys are compared with.
    /// </summary>
    [Theory]
    [InlineData("c: 1\na: 2\nb: 3\n", "a", 2, "b", 3)]
    [InlineData("d: 1\nb: 2\nc: 3\n", "b", 2, "c", 3)]
    public void KeyOrderingRule_Check_KeyOutOfOrder_LaterKeysAreComparedWithTheLastKeyInOrder(
        string text,
        string first,
        int firstLine,
        string second,
        int secondLine)
    {
        // Arrange: a text in which the keys after the first are all smaller than the first

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: both are reported, because each sorts before the first key
        Assert.Equal([Wrong(firstLine, 1, first), Wrong(secondLine, 1, second)], findings);
    }

    /// <summary>
    ///     Validates that every mapping is checked on its own, nested and in a sequence.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Check_NestedMappings_ChecksEachMappingOnItsOwn()
    {
        // Arrange: mappings in a sequence, each with its own order
        var text = Yaml.Lines("- b: 1", "  a: 2", "- d: 1", "  c: 2");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the second key of each mapping is reported
        Assert.Equal([Wrong(2, 3, "a"), Wrong(4, 3, "c")], findings);
    }

    /// <summary>
    ///     Validates that keys in order, equal keys, and keys that are not compared are not reported.
    /// </summary>
    [Theory]
    [InlineData("a: 1\nb: 2\n")]
    [InlineData("a: 1\na: 2\n")]
    [InlineData("z: 1\né: 2\n")]
    [InlineData("&x b: 1\na: 2\n")]
    [InlineData("!!str b: 1\na: 2\n")]
    [InlineData("? [b]\n: 1\na: 2\n")]
    [InlineData("b: 1\n---\na: 2\n")]
    [InlineData("[b: 1, a: 2]\n")]
    [InlineData("a: [d, c]\n")]
    [InlineData("a: 1\n\U0001F600: 2\n")]
    [InlineData("")]
    [InlineData("# only a comment\n")]
    [InlineData("- b\n- a\n")]
    public void KeyOrderingRule_Check_KeysInOrderOrNotCompared_ReportsNothing(string text)
    {
        // Arrange: a text whose keys are in order, equal, not compared, or in different mappings

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }


    /// <summary>
    ///     Validates that the order is by Unicode code point: upper case before lower case, and accents last.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Check_Order_IsByCodePoint()
    {
        // Arrange: keys whose code point order differs from a locale order
        var text = Yaml.Lines("A: 1", "a: 2", "B: 3");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: B sorts before a, so the key B is out of order
        Assert.Equal([Wrong(3, 1, "B")], findings);
    }

    /// <summary>
    ///     Validates that a character outside the Basic Multilingual Plane sorts by code point, after the characters
    ///     of the plane, which is different from the UTF-16 order.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Check_AstralCharacter_SortsAfterBasicMultilingualPlane()
    {
        // Arrange: an astral character followed by a wide letter, whose code point is smaller
        var text = Yaml.Lines("\U0001F600: 1", "\uFF21: 2");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the wide letter is out of order, and the column counts code points
        Assert.Equal([Wrong(2, 1, "\uFF21")], findings);
    }

    /// <summary>
    ///     Validates the comparison of two keys, including the empty key and a prefix.
    /// </summary>
    [Theory]
    [InlineData("a", "b", -1)]
    [InlineData("b", "a", 1)]
    [InlineData("a", "a", 0)]
    [InlineData("", "a", -1)]
    [InlineData("a", "", 1)]
    [InlineData("a", "ab", -1)]
    [InlineData("ab", "a", 1)]
    [InlineData("B", "a", -1)]
    [InlineData("\U0001F600", "\uFF21", 1)]
    [InlineData("\uFF21", "\U0001F600", -1)]
    public void KeyOrderingRule_Compare_TwoKeys_OrdersByCodePoint(string left, string right, int expected)
    {
        // Arrange: two keys

        // Act: compare them
        var result = KeyOrderingRule.Compare(left, right);

        // Assert: the sign is that of the code point order
        Assert.Equal(expected, Math.Sign(result));
    }

    /// <summary>
    ///     Validates that a null key is rejected by the comparison.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Compare_NullKey_ThrowsArgumentNullException()
    {
        // Arrange: no setup required

        // Act and assert: a null key on either side is rejected
        Assert.Throws<ArgumentNullException>(() => KeyOrderingRule.Compare(null!, "a"));
        Assert.Throws<ArgumentNullException>(() => KeyOrderingRule.Compare("a", null!));
    }

    /// <summary>
    ///     Validates that a key that an ignored pattern matches anywhere is left out of the check.
    /// </summary>
    [Theory]
    [InlineData("b: 1\nname: 2\na: 3\n", 3, "a", "^name$")]
    [InlineData("name: 1\nb: 2\nname2: 3\na: 4\n", 4, "a", "^name$")]
    [InlineData("b: 1\nfirst-name: 2\na: 3\n", 3, "a", "^name$")]
    [InlineData("b: 1\nname: 2\nfirst-name: 3\nc: 4\na: 5\n", 5, "a", "name")]
    [InlineData("b: 1\nxa: 2\nay: 3\na: 4\n", 4, "a", "^x", "y$")]
    public void KeyOrderingRule_Check_IgnoredKeys_AreLeftOutOfTheCheck(string text, int line, string key, params string[] patterns)
    {
        // Arrange: a text with keys that the patterns match, and one key out of order that they do not

        // Act: check with the patterns
        var findings = Check(text, patterns);

        // Assert: only the key out of order is reported
        Assert.Equal([Wrong(line, 1, key)], findings);
    }

    /// <summary>
    ///     Validates that an ignored key that is out of order is not reported and does not move the order.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Check_IgnoredKeyOutOfOrder_IsNotReported()
    {
        // Arrange: keys in order, with an ignored key in the middle that sorts before the first
        var text = Yaml.Lines("b: 1", "a-ignored: 2", "c: 3");

        // Act: check with a pattern for the ignored key
        var findings = Check(text, "ignored");

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the default is no ignored key.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_IsIgnored_NoPatterns_IsFalseForEveryKey()
    {
        // Arrange: the rule with the defaults
        var rule = CreateRule();

        // Act: ask about a key
        var ignored = rule.IsIgnored("name");

        // Assert: no key is ignored
        Assert.False(ignored);
    }

    /// <summary>
    ///     Validates that a key is ignored when a pattern matches anywhere in it, and not when none does.
    /// </summary>
    [Theory]
    [InlineData("name", true)]
    [InlineData("first-name", true)]
    [InlineData("other", false)]
    [InlineData("", false)]
    public void KeyOrderingRule_IsIgnored_Pattern_MatchesAnywhereInTheKey(string key, bool expected)
    {
        // Arrange: a rule that ignores keys that contain "name"
        var rule = CreateRule("name");

        // Act: ask about the key
        var ignored = rule.IsIgnored(key);

        // Assert: the answer follows the pattern
        Assert.Equal(expected, ignored);
    }

    /// <summary>
    ///     Validates that a null key is rejected by the question about ignored keys.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_IsIgnored_NullKey_ThrowsArgumentNullException()
    {
        // Arrange: the rule with the defaults
        var rule = CreateRule();

        // Act and assert: a null key is rejected
        Assert.Throws<ArgumentNullException>(() => rule.IsIgnored(null!));
    }

    /// <summary>
    ///     Validates that carriage return line feed endings give the same findings as line feed endings.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Check_CrlfAndLf_GiveSameFindings()
    {
        // Arrange: the same document with both line endings
        var lf = Yaml.Lines("b: 1", "a: 2");
        var crlf = Yaml.LinesCrlf("b: 1", "a: 2");

        // Act: check both
        var lfFindings = Check(lf);
        var crlfFindings = Check(crlf);

        // Assert: the findings are equal
        Assert.Equal([Wrong(2, 1, "a")], lfFindings);
        Assert.Equal(lfFindings, crlfFindings);
    }

    /// <summary>
    ///     Validates that a text without a final line break is checked like one with it.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Check_NoFinalLineBreak_ReportsLikeWithOne()
    {
        // Arrange: a document that ends without a line break
        var text = Yaml.LinesWithoutFinalNewline("b: 1", "a: 2");

        // Act: check
        var findings = Check(text);

        // Assert: the key out of order is reported
        Assert.Equal([Wrong(2, 1, "a")], findings);
    }

    /// <summary>
    ///     Validates that the column counts code points, so that an astral character does not shift a finding.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Check_AstralCharacterBeforeKey_ReportsCodePointColumn()
    {
        // Arrange: a flow mapping whose first key holds an astral character, followed by a key that sorts before it
        const string text = "{b\U0001F600: 1, a: 2}\n";

        // Act: check
        var findings = Check(text);

        // Assert: the column of the second key counts the astral character as one
        Assert.Equal([Wrong(1, 9, "a")], findings);
    }

    /// <summary>
    ///     Validates that every document of a stream is checked on its own.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Check_SeveralDocuments_ChecksEachOne()
    {
        // Arrange: two documents that are each out of order, and a key that is in order across them
        var text = Yaml.Lines("---", "b: 1", "a: 2", "---", "c: 1", "---", "b: 1", "a: 2");

        // Act: check
        var findings = Check(text);

        // Assert: one finding in each of the first and the last document
        Assert.Equal([Wrong(3, 1, "a"), Wrong(8, 1, "a")], findings);
    }

    /// <summary>
    ///     Validates that a syntax error does not stop the rule from checking the text before it.
    /// </summary>
    [Theory]
    [InlineData("b: 1\na: 2\nd: [\n")]
    [InlineData("b: 1\na: 2\nc: 'x\n")]
    public void KeyOrderingRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError(string text)
    {
        // Arrange: a text whose scanner fails after the key that is out of order

        // Act: check
        var findings = Check(text);

        // Assert: the key out of order before the error is reported
        Assert.Equal([Wrong(2, 1, "a")], findings);
    }

    /// <summary>
    ///     Validates that a failure before any token was settled leaves nothing to check and does not throw.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Check_FailureBeforeContent_ReportsNothing()
    {
        // Arrange: a text that the scanner rejects at the first character
        const string text = "'";

        // Act: check
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the violations that a fixer needs carry the mapping, the entry, and the key before it.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_FindViolations_KeyOutOfOrder_ReturnsMappingEntryAndPrevious()
    {
        // Arrange: a mapping with a key out of order
        var stream = SourceDocument.Create(Yaml.Lines("b: 1", "a:", "  - x", "c: 3")).Tokens;
        var rule = CreateRule();

        // Act: find the violations
        var violations = rule.FindViolations(stream);

        // Assert: one violation for a, after b, in a mapping of three entries that ends before the end of the stream
        var violation = Assert.Single(violations);
        Assert.Multiple(
            () => Assert.Equal(["b", "a", "c"], violation.Mapping.Entries.Select(e => e.Key)),
            () => Assert.Equal("a", violation.Entry.Key),
            () => Assert.Equal("b", violation.Previous.Key),
            () => Assert.Equal(violation.Mapping.Entries[2].KeyTokenIndex, violation.Entry.EndTokenIndex),
            () => Assert.False(violation.Mapping.IsFlow));
    }

    /// <summary>
    ///     Validates that the finder rejects a null token view.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_FindViolations_NullStream_ThrowsArgumentNullException()
    {
        // Arrange: the rule
        var rule = CreateRule();

        // Act and assert: a null token view is rejected
        Assert.Throws<ArgumentNullException>(() => rule.FindViolations(null!));
    }

    /// <summary>
    ///     Validates that the rule has its identifier and is created from no options.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Create_NoOptions_CreatesRuleWithId()
    {
        // Arrange: no options

        // Act: create the rule
        var creation = Create();

        // Assert: a rule with the identifier and the descriptor name, and no problem
        Assert.Multiple(
            () => Assert.Empty(creation.Problems),
            () => Assert.Equal("key-ordering", creation.Rule!.Id),
            () => Assert.Equal("key-ordering", KeyOrderingRule.Descriptor.Id));
    }

    /// <summary>
    ///     Validates that a value that is not a list of text is reported with the option name.
    /// </summary>
    [Theory]
    [InlineData("text")]
    [InlineData("boolean")]
    [InlineData("integer")]
    public void KeyOrderingRule_Create_IgnoredKeysOfWrongKind_ReportsOptionProblem(string kind)
    {
        // Arrange: a value that is not a list
        var value = kind switch
        {
            "text" => OptionValue.Text("name"),
            "boolean" => OptionValue.Boolean(true),
            _ => OptionValue.Integer(1)
        };

        // Act: create the rule
        var creation = Create(("ignored-keys", value));

        // Assert: no rule, and one problem that names the option
        Assert.Null(creation.Rule);
        var problem = Assert.Single(creation.Problems);
        Assert.Equal("ignored-keys", problem.OptionName);
        Assert.Contains("must be a list of text values", problem.Message);
    }

    /// <summary>
    ///     Validates that a pattern that is not a valid regular expression is reported with the option name.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Create_InvalidPattern_ReportsOptionProblem()
    {
        // Arrange: a list with a valid and an invalid pattern
        // Act: create the rule
        var creation = Create(("ignored-keys", OptionValue.List(["name", "("])));

        // Assert: no rule, and one problem that names the option and quotes the pattern
        Assert.Null(creation.Rule);
        var problem = Assert.Single(creation.Problems);
        Assert.Equal("ignored-keys", problem.OptionName);
        Assert.Contains("\"(\"", problem.Message);
    }

    /// <summary>
    ///     Validates that an empty list of patterns is accepted and ignores nothing.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Create_EmptyList_IgnoresNothing()
    {
        // Arrange: a text that is out of order and an empty list of patterns
        var text = Yaml.Lines("b: 1", "a: 2");

        // Act: check with the empty list
        var findings = Check(text);

        // Assert: the key is reported
        Assert.Equal([Wrong(2, 1, "a")], findings);
    }

    /// <summary>
    ///     Validates that an unknown option is reported together with an invalid one.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Create_UnknownAndInvalidOptions_AreReportedTogether()
    {
        // Arrange: an unknown option and an invalid known one
        // Act: create the rule
        var creation = Create(("locale", OptionValue.Text("en_US")), ("ignored-keys", OptionValue.Integer(1)));

        // Assert: both are reported by name
        Assert.Null(creation.Rule);
        Assert.Equal(["ignored-keys", "locale"], creation.Problems.Select(p => p.OptionName).Order(StringComparer.Ordinal));
    }

    /// <summary>
    ///     Validates that a null document is rejected when the rule is called, not when the findings are read.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: the rule
        var rule = CreateRule();

        // Act and assert: the call throws before the result is enumerated
        Assert.Throws<ArgumentNullException>(() => rule.Check(null!));
    }

    /// <summary>
    ///     Validates that the fix sorts the entries of a mapping, keeping the comments of each entry with it,
    ///     leaving blank lines where they are, and that the data is the same up to the order of the keys.
    /// </summary>
    [Theory]
    [InlineData("b: 1\na: 2\n", "a: 2\nb: 1\n")]
    [InlineData("c: 1\nb: 2\na: 3\n", "a: 3\nb: 2\nc: 1\n")]
    [InlineData("b: 1\na: 2\nb: 3\n", "a: 2\nb: 1\nb: 3\n")]
    [InlineData("a: 1\nB: 2\n", "B: 2\na: 1\n")]
    [InlineData("# about b\nb: 1  # tb\n# about a\na: 2\n", "# about a\na: 2\n# about b\nb: 1  # tb\n")]
    [InlineData("b: 1\n\na: 2\n", "a: 2\n\nb: 1\n")]
    [InlineData("b:\n  x: 1\n  y: 2\na: 0\n", "a: 0\nb:\n  x: 1\n  y: 2\n")]
    [InlineData("b: |\n  text\n  more\na: 0\n", "a: 0\nb: |\n  text\n  more\n")]
    [InlineData("b:\n  x: 1\n  # trailing\na: 2\n", "a: 2\nb:\n  x: 1\n  # trailing\n")]
    [InlineData("a:\n  d: 1\n  c: 2\n", "a:\n  c: 2\n  d: 1\n")]
    [InlineData("b:\n  d: 1\n  c: 2\na: 0\n", "a: 0\nb:\n  c: 2\n  d: 1\n")]
    [InlineData("b: 1\na: 2", "a: 2\nb: 1")]
    [InlineData("b: 1\r\na: 2\r\n", "a: 2\r\nb: 1\r\n")]
    [InlineData("b: 1\na: 2\n---\nd: 1\nc: 2\n", "a: 2\nb: 1\n---\nc: 2\nd: 1\n")]
    [InlineData("{b: 1, a: 2}\n", "{a: 2, b: 1}\n")]
    [InlineData("{c: 1, b: 2, a: 3}\n", "{a: 3, b: 2, c: 1}\n")]
    [InlineData("x: {b: 1, a: [1, 2]}\n", "x: {a: [1, 2], b: 1}\n")]
    [InlineData("{b: 1,\n a: 2}\n", "{a: 2,\n b: 1}\n")]
    [InlineData("- b: 1\n  a: 2\n", "- a: 2\n  b: 1\n")]
    [InlineData("- c: 1\n  b: 2\n  a: 3\n- y: 1\n  x: 2\n", "- a: 3\n  b: 2\n  c: 1\n- x: 2\n  y: 1\n")]
    [InlineData("a: 1\nb: 2\n", "a: 1\nb: 2\n")]
    [InlineData("", "")]
    public void KeyOrderingRule_Fix_UnorderedKeys_AreSortedWithTheirComments(string text, string expected)
    {
        // Arrange: mappings with keys out of order, block and flow, nested and in sequences

        // Act: fix with only this rule enabled, allowing the change of the key order
        var fixedFile = FixSupport.FixOnlyRelaxed(text, DataRelaxation.KeyOrder, "key-ordering");

        // Assert: the expected text and no problem left
        Assert.Equal(expected, fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that a document with a syntax error is not changed.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Fix_SyntaxError_LeavesTheTextUnchanged()
    {
        // Arrange: keys out of order in a document whose flow sequence is not closed
        const string text = "b: 1\na: [2\n";

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnlyRelaxed(text, DataRelaxation.KeyOrder, "key-ordering");

        // Assert: unchanged
        Assert.Equal(text, fixedFile.FixedText);
    }

    /// <summary>
    ///     Validates that ignored keys and entries that the rule does not check keep their place while the others
    ///     are sorted around them.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Fix_IgnoredKeys_KeepTheirPlace()
    {
        // Arrange: an ignored key between two keys that are out of order
        const string text = "b: 1\nx-z: 2\na: 3\n";

        // Act: fix with the ignored pattern
        var fixedFile = FixSupport.FixOnlyRelaxed(text, DataRelaxation.KeyOrder, "key-ordering", ("ignored-keys", OptionValue.List(["^x-"])));

        // Assert: the ignored key stays in the middle
        Assert.Equal("a: 3\nx-z: 2\nb: 1\n", fixedFile.FixedText);
    }

    /// <summary>
    ///     Validates that a mapping that cannot be sorted without breaking an alias is left alone and the refusal
    ///     is reported.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Fix_AliasWouldComeBeforeItsAnchor_IsRefused()
    {
        // Arrange: sorting would put the alias before the anchor
        const string text = "z: &x 1\na: *x\n";

        // Act: fix
        var fixedFile = FixSupport.FixOnlyRelaxed(text, DataRelaxation.KeyOrder, "key-ordering");

        // Assert: the text is unchanged and the refusal is reported
        Assert.Equal(text, fixedFile.FixedText);
        Assert.NotEmpty(fixedFile.RefusedFixes);
    }

    /// <summary>
    ///     Validates the contract of the rule as a fixable rule: partially fixable, only with the unsafe fixes, in the
    ///     layout phase, with the relaxation of the key order.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Analyze_Contract_PartialFixabilityUnsafeLayoutPhaseAndKeyOrderRelaxation()
    {
        // Arrange: the rule created with the defaults
        var rule = RuleFixing.Create(KeyOrderingRule.Descriptor);

        // Act and assert: the catalog and the rule agree, and the arguments are validated
        Assert.Equal(RuleFixability.Partial, RuleCatalog.GetFixability("key-ordering"));
        Assert.Equal(FixSafety.Unsafe, RuleCatalog.GetFixSafety("key-ordering"));
        Assert.Equal(FixSafety.Unsafe, rule.Safety);
        Assert.Equal(FixPhase.Layout, rule.Phase);
        Assert.Equal(DataRelaxation.KeyOrder, rule.Relaxation);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Analyze(null!, FixContext.Default)).ParamName);
        Assert.Equal("context", Assert.Throws<ArgumentNullException>(() => rule.Analyze(SourceDocument.Create("a: 1\n"), null!)).ParamName);
    }

    /// <summary>
    ///     Validates that every finding of a mapping carries the same edits, which sort the whole mapping.
    /// </summary>
    [Fact]
    public void KeyOrderingRule_Analyze_TwoFindingsInOneMapping_ShareTheEditsThatSortIt()
    {
        // Arrange: a mapping with two keys out of order
        const string text = "c: 1\nb: 2\na: 3\n";

        // Act: analyze with the defaults
        var fixes = RuleFixing.Analyze(KeyOrderingRule.Descriptor, text);

        // Assert: two findings with equal edits that produce the sorted text
        Assert.Equal(2, fixes.Count);
        Assert.Equal(fixes[0].Edits, fixes[1].Edits);
        Assert.Equal("a: 3\nb: 2\nc: 1\n", RuleFixing.Apply(text, [fixes[0]]));
    }
}
