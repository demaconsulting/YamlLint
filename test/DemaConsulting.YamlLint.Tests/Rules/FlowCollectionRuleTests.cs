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
///     Unit tests for <see cref="FlowCollectionRule"/>, run once for each rule that derives from it.
/// </summary>
/// <remarks>
///     <para>
///         The rules for braces and brackets share one algorithm, so one set of tests runs against both: the test
///         texts are written for flow mappings, and for the rule for brackets every <c>{</c> and <c>}</c> becomes
///         <c>[</c> and <c>]</c> and the other way round, so a text with a flow sequence inside a flow mapping becomes
///         a text with a flow mapping inside a flow sequence. The expected findings are the output of yamllint 1.38
///         for the texts of the rule for braces, and for the swapped texts of the rule for brackets. Directive
///         comments are applied by the linting engine, not by the rule; the engine tests cover them.
///     </para>
///     <para>
///         The class is abstract so that the test framework runs the tests only through the two derived classes,
///         <see cref="BracesRuleTests"/> and <see cref="BracketsRuleTests"/>.
///     </para>
/// </remarks>
public abstract class FlowCollectionRuleTests
{
    /// <summary>
    ///     Gets the descriptor of the rule under test.
    /// </summary>
    internal abstract RuleDescriptor Descriptor { get; }

    /// <summary>
    ///     Gets a value indicating whether the rule under test is the rule for braces (otherwise brackets).
    /// </summary>
    internal abstract bool UsesBraces { get; }

    /// <summary>
    ///     Gets the word of the rule in the spacing messages.
    /// </summary>
    internal string Word => UsesBraces ? "braces" : "brackets";

    /// <summary>
    ///     Gets the message for a forbidden collection.
    /// </summary>
    private string Forbidden => UsesBraces ? "forbidden flow mapping" : "forbidden flow sequence";

    /// <summary>
    ///     Gets the message for too many spaces inside a collection.
    /// </summary>
    private string TooMany => "too many spaces inside " + Word;

    /// <summary>
    ///     Gets the message for too few spaces inside a collection.
    /// </summary>
    private string TooFew => "too few spaces inside " + Word;

    /// <summary>
    ///     Gets the message for too many spaces inside an empty collection.
    /// </summary>
    private string TooManyEmpty => "too many spaces inside empty " + Word;

    /// <summary>
    ///     Gets the message for too few spaces inside an empty collection.
    /// </summary>
    private string TooFewEmpty => "too few spaces inside empty " + Word;

    /// <summary>
    ///     Turns a text that is written for flow mappings into the text for the rule under test.
    /// </summary>
    /// <param name="text">The text, with flow mappings in braces and flow sequences in brackets.</param>
    /// <returns>The same text for the rule for braces; the text with braces and brackets swapped otherwise.</returns>
    internal string Map(string text) => UsesBraces
        ? text
        : new string([.. text.Select(c => c switch { '{' => '[', '[' => '{', '}' => ']', ']' => '}', _ => c })]);

    /// <summary>
    ///     Creates the rule from the given options.
    /// </summary>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The creation result.</returns>
    internal RuleCreation Create(params (string Name, OptionValue Value)[] options) =>
        Descriptor.Create(options.ToDictionary(o => o.Name, o => o.Value));

    /// <summary>
    ///     Checks a text, written for flow mappings, with a rule created from the given options.
    /// </summary>
    /// <param name="text">The text of the document, with flow mappings in braces.</param>
    /// <param name="options">The options as pairs of name and value.</param>
    /// <returns>The findings.</returns>
    internal List<RuleFinding> Check(string text, params (string Name, OptionValue Value)[] options) =>
        [.. Create(options).Rule!.Check(SourceDocument.Create(Map(text)))];

    /// <summary>
    ///     Creates an option that is a whole number.
    /// </summary>
    /// <param name="name">The option name.</param>
    /// <param name="value">The value.</param>
    /// <returns>The option.</returns>
    private static (string Name, OptionValue Value) Number(string name, int value) => (name, OptionValue.Integer(value));

    /// <summary>
    ///     Creates the option <c>forbid</c> with a text value.
    /// </summary>
    /// <param name="value">The value, <c>true</c>, <c>false</c>, or <c>non-empty</c>.</param>
    /// <returns>The option, with a boolean value for <c>true</c> and <c>false</c> and a text value otherwise.</returns>
    private static (string Name, OptionValue Value) Forbid(string value) =>
        ("forbid", value is "true" or "false" ? OptionValue.Boolean(value == "true") : OptionValue.Text(value));

    /// <summary>
    ///     Validates that, by default, spaces just inside the opening or closing token are reported at the last space.
    /// </summary>
    [Theory]
    [InlineData("{ a}\n", 1, 2)]
    [InlineData("{  a}\n", 1, 3)]
    [InlineData("{a }\n", 1, 3)]
    [InlineData("{a   }\n", 1, 5)]
    [InlineData("x: { a}\n", 1, 5)]
    [InlineData("x:\n  { a}\n", 2, 4)]
    public void FlowCollectionRule_Check_SpacesInside_ReportsAtLastSpace(string text, int line, int column)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding with the message, at the last space
        Assert.Equal([new RuleFinding(line, column, TooMany)], findings);
    }

    /// <summary>
    ///     Validates that spaces after the opening token and before the closing token are both reported, in column
    ///     order.
    /// </summary>
    [Theory]
    [InlineData("{  a  }\n", 3, 6)]
    [InlineData("{ a, b }\n", 2, 7)]
    public void FlowCollectionRule_Check_SpacesOnBothSides_ReportsBothInOrder(string text, int opening, int closing)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the finding at the opening token first, then the one at the closing token
        Assert.Equal([new RuleFinding(1, opening, TooMany), new RuleFinding(1, closing, TooMany)], findings);
    }

    /// <summary>
    ///     Validates that, by default, spaces inside an empty collection are reported at the last space with the
    ///     message for an empty collection.
    /// </summary>
    [Theory]
    [InlineData("{ }\n", 1, 2)]
    [InlineData("{   }\n", 1, 4)]
    [InlineData("a: {  }\n", 1, 6)]
    public void FlowCollectionRule_Check_SpacesInsideEmpty_ReportsAtLastSpace(string text, int line, int column)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: one finding with the message for an empty collection, at the last space
        Assert.Equal([new RuleFinding(line, column, TooManyEmpty)], findings);
    }

    /// <summary>
    ///     Validates that every collection of nested collections is checked, and that the other kind of collection is
    ///     not.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Check_NestedCollections_ChecksEachOfItsOwnKind()
    {
        // Arrange: a collection that holds one of the other kind, and the other way round
        var inside = "{ [a] }\n";
        var outside = "[ {a} ]\n";

        // Act: check both with the defaults
        var insideFindings = Check(inside);
        var outsideFindings = Check(outside);

        // Assert: only the collection of the kind of the rule is reported
        Assert.Equal([new RuleFinding(1, 2, TooMany), new RuleFinding(1, 6, TooMany)], insideFindings);
        Assert.Empty(outsideFindings);
    }

    /// <summary>
    ///     Validates that the opening and closing tokens of collections inside collections of the same kind are all
    ///     checked.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Check_SameKindNested_ChecksEveryToken()
    {
        // Arrange: collections of the same kind inside each other, with spaces inside the outermost and the innermost
        var text = Yaml.Lines("a: { b: {c: { d }}}");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the outermost opening token and the opening and closing tokens of the innermost collection are
        // reported
        Assert.Equal([new RuleFinding(1, 5, TooMany), new RuleFinding(1, 14, TooMany), new RuleFinding(1, 16, TooMany)], findings);
    }

    /// <summary>
    ///     Validates that text with no spaces inside a collection, or with no collection of the kind, is not reported.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("\n")]
    [InlineData("# only a comment\n")]
    [InlineData("a: 1\n")]
    [InlineData("{a}\n")]
    [InlineData("{}\n")]
    [InlineData("{a, b}\n")]
    [InlineData("x: {a}\n")]
    [InlineData("[ a ]\n")]
    [InlineData("a: \"{ x }\"\n")]
    public void FlowCollectionRule_Check_Compliant_ReportsNothing(string text)
    {
        // Arrange: the text under test

        // Act: check with the defaults, and with the default limits given explicitly
        var byDefault = Check(text);
        var explicitly = Check(text, Number("min-spaces-inside", 0), Number("max-spaces-inside", 0), Forbid("false"));

        // Assert: nothing is reported either way
        Assert.Empty(byDefault);
        Assert.Empty(explicitly);
    }

    /// <summary>
    ///     Validates that nothing is reported for the side of a collection whose neighbor is on another line.
    /// </summary>
    [Theory]
    [InlineData("{\n  a\n}\n")]
    [InlineData("{ # comment\n a}\n")]
    [InlineData("{ \n a}\n")]
    [InlineData("{a\n}\n")]
    [InlineData("{a   \n}\n")]
    [InlineData("{\n}\n")]
    [InlineData("{   \n}\n")]
    [InlineData("{a, # comment\n  b}\n")]
    public void FlowCollectionRule_Check_NeighborOnAnotherLine_ReportsNothing(string text)
    {
        // Arrange: the text under test

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the side of a collection that is on the same line is still checked when the other side is
    ///     on another line.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Check_OneSideOnAnotherLine_ChecksTheOtherSide()
    {
        // Arrange: a collection that ends on a line with spaces before its closing token
        var text = Yaml.Lines("{a: 1,", "  b: 2 }");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: only the closing token is reported
        Assert.Equal([new RuleFinding(2, 7, TooMany)], findings);
    }

    /// <summary>
    ///     Validates that, with forbid on, every collection is reported at the column after its opening token, and
    ///     that the opening token is not checked for spaces.
    /// </summary>
    [Theory]
    [InlineData("{a}\n", 1, 2, 0)]
    [InlineData("{}\n", 1, 2, 0)]
    [InlineData("{ a }\n", 1, 2, 0)]
    [InlineData("a: {b: {c}}\n", 1, 5, 9)]
    [InlineData("\U0001F600: {a}\n", 1, 5, 0)]
    public void FlowCollectionRule_Check_ForbidTrue_ReportsEveryCollection(string text, int line, int first, int second)
    {
        // Arrange: the text under test

        // Act: check with every collection forbidden
        var findings = Check(text, Forbid("true"))
            .Where(f => f.Message == Forbidden)
            .ToList();

        // Assert: one finding per opening token, at the column after it
        var expected = new List<RuleFinding> { new(line, first, Forbidden) };
        if (second != 0)
        {
            expected.Add(new RuleFinding(line, second, Forbidden));
        }

        Assert.Equal(expected, findings);
    }

    /// <summary>
    ///     Validates that, with forbid on, the closing token is still checked for spaces and the opening token is
    ///     not.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Check_ForbidTrue_StillChecksTheClosingToken()
    {
        // Arrange: a collection with spaces inside, and one with too few spaces when one is required
        var text = Yaml.Lines("{ a }");

        // Act: check with every collection forbidden
        var findings = Check(text, Forbid("true"));

        // Assert: the collection is reported, and the spaces before the closing token, but not those after the
        // opening token
        Assert.Equal([new RuleFinding(1, 2, Forbidden), new RuleFinding(1, 4, TooMany)], findings);
    }

    /// <summary>
    ///     Validates that, with forbid set to non-empty, only the collections with content are reported.
    /// </summary>
    [Theory]
    [InlineData("{a}\n", 1, 2)]
    [InlineData("a: {b: {}}\n", 1, 5)]
    public void FlowCollectionRule_Check_ForbidNonEmpty_ReportsOnlyCollectionsWithContent(string text, int line, int column)
    {
        // Arrange: the text under test

        // Act: check with the collections that are not empty forbidden, and spaces allowed so that only the
        // forbidden collection is reported
        var findings = Check(text, Forbid("non-empty"), Number("max-spaces-inside", -1))
            .Where(f => f.Message == Forbidden)
            .ToList();

        // Assert: the collection with content is reported
        Assert.Equal([new RuleFinding(line, column, Forbidden)], findings);
    }

    /// <summary>
    ///     Validates that, with forbid set to non-empty, an empty collection is allowed but is still checked for
    ///     spaces.
    /// </summary>
    [Theory]
    [InlineData("{}\n", 0)]
    [InlineData("{ }\n", 1)]
    public void FlowCollectionRule_Check_ForbidNonEmpty_EmptyCollectionIsChecked(string text, int expected)
    {
        // Arrange: the text under test

        // Act: check with the collections that are not empty forbidden
        var findings = Check(text, Forbid("non-empty"));

        // Assert: nothing for the empty collection, and the spaces of the other are reported as empty
        Assert.Equal(expected, findings.Count);
        Assert.All(findings, f => Assert.Equal(new RuleFinding(1, 2, TooManyEmpty), f));
    }

    /// <summary>
    ///     Validates that forbid set to false reports no collection.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Check_ForbidFalse_ReportsNoCollection()
    {
        // Arrange: a collection with content, and an empty one
        var text = Yaml.Lines("a: {b}", "c: {}");

        // Act: check with forbid set to false
        var findings = Check(text, Forbid("false"));

        // Assert: nothing is reported
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates the upper limit inside a collection: the option sets it, and a gap equal to it is accepted.
    /// </summary>
    [Theory]
    [InlineData(0, 1, 2)]
    [InlineData(0, 0, 0)]
    [InlineData(1, 1, 0)]
    [InlineData(1, 2, 2)]
    [InlineData(2, 2, 0)]
    [InlineData(2, 3, 2)]
    [InlineData(3, 3, 0)]
    public void FlowCollectionRule_Check_MaxSpacesInside_SetsTheLimit(int limit, int spaces, int expected)
    {
        // Arrange: a collection with the given number of spaces inside on both sides
        var text = "{" + Yaml.Spaces(spaces) + "a" + Yaml.Spaces(spaces) + "}\n";

        // Act: check with the limit and no lower limit
        var findings = Check(text, Number("max-spaces-inside", limit));

        // Assert: both sides are reported when the spaces exceed the limit, each at its last space
        Assert.Equal(expected, findings.Count);
        Assert.All(findings, f => Assert.Equal(TooMany, f.Message));
        if (expected > 0)
        {
            Assert.Equal([1 + spaces, 2 + (2 * spaces)], findings.Select(f => f.Column));
        }
    }

    /// <summary>
    ///     Validates the lower limit inside a collection: the option sets it, and a gap equal to it is accepted.
    /// </summary>
    [Theory]
    [InlineData(1, 0, 2)]
    [InlineData(1, 1, 0)]
    [InlineData(2, 1, 2)]
    [InlineData(2, 2, 0)]
    [InlineData(2, 3, 0)]
    [InlineData(3, 2, 2)]
    public void FlowCollectionRule_Check_MinSpacesInside_SetsTheLimit(int limit, int spaces, int expected)
    {
        // Arrange: a collection with the given number of spaces inside on both sides
        var text = "{" + Yaml.Spaces(spaces) + "a" + Yaml.Spaces(spaces) + "}\n";

        // Act: check with the limit and no upper limit
        var findings = Check(text, Number("min-spaces-inside", limit), Number("max-spaces-inside", -1));

        // Assert: both sides are reported when there are fewer spaces than the limit, each at the next token
        Assert.Equal(expected, findings.Count);
        Assert.All(findings, f => Assert.Equal(TooFew, f.Message));
        if (expected > 0)
        {
            Assert.Equal([2 + spaces, 3 + (2 * spaces)], findings.Select(f => f.Column));
        }
    }

    /// <summary>
    ///     Validates that -1 switches off the upper and the lower limit inside a collection, each on its own.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Check_MinusOneInside_SwitchesOffThatCheck()
    {
        // Arrange: a collection with many spaces and one with none
        var many = Yaml.Lines("{      a      }");
        var none = Yaml.Lines("{a}");

        // Act: check each with the matching limit off and the other limit at its default
        var manyFindings = Check(many, Number("max-spaces-inside", -1));
        var noneFindings = Check(none, Number("min-spaces-inside", -1));

        // Assert: nothing is reported, and the other limit still holds
        Assert.Empty(manyFindings);
        Assert.Empty(noneFindings);
        Assert.Equal(2, Check(many, Number("min-spaces-inside", -1)).Count);
        Assert.Equal(2, Check(none, Number("max-spaces-inside", -1), Number("min-spaces-inside", 1)).Count);
    }

    /// <summary>
    ///     Validates that the options for an empty collection, when they are -1 or not set, use the limits for a
    ///     collection with content.
    /// </summary>
    [Theory]
    [InlineData("{}\n", "few", 2)]
    [InlineData("{ }\n", "none", 0)]
    [InlineData("{  }\n", "many", 3)]
    public void FlowCollectionRule_Check_EmptyOptionsNotSet_UseTheLimitsInside(string text, string kind, int column)
    {
        // Arrange: exactly one space is required inside, and the options for an empty collection are not set

        // Act: check with the limits
        var unset = Check(text, Number("min-spaces-inside", 1), Number("max-spaces-inside", 1));
        var minusOne = Check(
            text,
            Number("min-spaces-inside", 1),
            Number("max-spaces-inside", 1),
            Number("min-spaces-inside-empty", -1),
            Number("max-spaces-inside-empty", -1));

        // Assert: the empty collection is held to the limits inside, in both cases
        List<RuleFinding> expected = kind switch
        {
            "few" => [new RuleFinding(1, column, TooFewEmpty)],
            "many" => [new RuleFinding(1, column, TooManyEmpty)],
            _ => []
        };
        Assert.Equal(expected, unset);
        Assert.Equal(expected, minusOne);
    }

    /// <summary>
    ///     Validates that the options for an empty collection set their own limits, and that a gap equal to a limit is
    ///     accepted.
    /// </summary>
    [Theory]
    [InlineData("{}\n", 1, 2)]
    [InlineData("{ }\n", 0, 0)]
    [InlineData("{  }\n", 1, 3)]
    public void FlowCollectionRule_Check_EmptyOptions_SetTheirOwnLimits(string text, int count, int column)
    {
        // Arrange: exactly one space is required inside an empty collection, and none inside the others

        // Act: check with the limits for the empty collection
        var findings = Check(text, Number("min-spaces-inside-empty", 1), Number("max-spaces-inside-empty", 1));

        // Assert: reported with the message for an empty collection
        Assert.Equal(count, findings.Count);
        Assert.All(findings, f => Assert.Equal(column, f.Column));
        Assert.All(findings, f => Assert.Contains("empty", f.Message, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that the limits for an empty collection do not change the limits for a collection with content,
    ///     and the other way round.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Check_EmptyAndNonEmptyLimits_AreIndependent()
    {
        // Arrange: two to three spaces inside a collection with content, and none or one inside an empty one
        var text = Yaml.Lines("{a}", "{}", "{ }", "{  }");

        // Act: check with the limits
        var findings = Check(
            text,
            Number("min-spaces-inside", 2),
            Number("max-spaces-inside", 3),
            Number("min-spaces-inside-empty", 0),
            Number("max-spaces-inside-empty", 1));

        // Assert: the collection with content is too tight, and the empty collection with two spaces is too wide
        Assert.Equal(
            [
                new RuleFinding(1, 2, TooFew),
                new RuleFinding(1, 3, TooFew),
                new RuleFinding(4, 3, TooManyEmpty)
            ],
            findings);
    }

    /// <summary>
    ///     Validates that, when the upper limit inside is -1, the empty collection is not checked unless it has its own
    ///     limit.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Check_MinusOneInsideAndEmptyNotSet_DoesNotCheckEmptyCollection()
    {
        // Arrange: an empty collection with many spaces
        var text = Yaml.Lines("{    }");

        // Act: check with the upper limit inside off, with and without a limit for the empty collection
        var inherited = Check(text, Number("max-spaces-inside", -1));
        var own = Check(text, Number("max-spaces-inside", -1), Number("max-spaces-inside-empty", 0));

        // Assert: nothing is reported without a limit of its own, and the spaces are reported with one
        Assert.Empty(inherited);
        Assert.Equal([new RuleFinding(1, 5, TooManyEmpty)], own);
    }

    /// <summary>
    ///     Validates the limits of the relaxed preset: one space inside is accepted and two are not.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Check_OneSpaceAllowed_AcceptsOneAndReportsTwo()
    {
        // Arrange: collections with one and with two spaces inside
        var one = Yaml.Lines("{ a }");
        var two = Yaml.Lines("{  a  }");

        // Act: check with up to one space allowed inside
        var oneFindings = Check(one, Number("max-spaces-inside", 1));
        var twoFindings = Check(two, Number("max-spaces-inside", 1));

        // Assert: one space is accepted, and two are reported
        Assert.Empty(oneFindings);
        Assert.Equal([new RuleFinding(1, 3, TooMany), new RuleFinding(1, 6, TooMany)], twoFindings);
    }

    /// <summary>
    ///     Validates that carriage return line feed endings give the same findings as line feed endings.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Check_CrlfAndLf_GiveSameFindings()
    {
        // Arrange: the same lines with both line endings
        string[] lines = ["a: { b }", "c: { }", "d: {e}"];
        var rule = Create(Forbid("false")).Rule!;

        // Act: check both
        var lf = rule.Check(SourceDocument.Create(Map(Yaml.Lines(lines)))).ToList();
        var crlf = rule.Check(SourceDocument.Create(Map(Yaml.LinesCrlf(lines)))).ToList();

        // Assert: the same three findings
        Assert.Equal(lf, crlf);
        Assert.Equal(3, lf.Count);
    }

    /// <summary>
    ///     Validates that a text without a final line break is checked like one with it.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Check_NoFinalLineBreak_ReportsLikeWithOne()
    {
        // Arrange: a collection with spaces inside, without a final line feed
        var text = Yaml.LinesWithoutFinalNewline("{ a }");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: both sides are reported
        Assert.Equal([new RuleFinding(1, 2, TooMany), new RuleFinding(1, 4, TooMany)], findings);
    }

    /// <summary>
    ///     Validates that the columns count code points, so that characters outside the Basic Multilingual Plane
    ///     do not shift a finding.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Check_AstralCharacterInside_ReportsCodePointColumn()
    {
        // Arrange: a collection with an astral character and a space before its closing token
        var text = Yaml.Lines("{\U0001F600 }");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the column counts the astral character once
        Assert.Equal([new RuleFinding(1, 3, TooMany)], findings);
    }

    /// <summary>
    ///     Validates that every document of a stream is checked.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Check_SeveralDocuments_ChecksEachOne()
    {
        // Arrange: two documents with a violation each
        var text = Yaml.Lines("---", "{ a}", "...", "---", "{b }");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: both are reported, in order
        Assert.Equal([new RuleFinding(2, 2, TooMany), new RuleFinding(5, 3, TooMany)], findings);
    }

    /// <summary>
    ///     Validates that a syntax error does not stop the rule from checking the text before the error.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Check_TextWithSyntaxError_ChecksTokensBeforeTheError()
    {
        // Arrange: a collection with spaces inside, and a quoted scalar that is never closed
        var text = Yaml.Lines("x: { a }", "b: 'x");

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: the findings before the error are reported
        Assert.Equal([new RuleFinding(1, 5, TooMany), new RuleFinding(1, 7, TooMany)], findings);
    }

    /// <summary>
    ///     Validates that a failure before any token was settled leaves nothing to check and does not throw.
    /// </summary>
    [Theory]
    [InlineData("'x\n")]
    [InlineData("{ a, 'x\n")]
    public void FlowCollectionRule_Check_FailureBeforeContent_ReportsNothing(string text)
    {
        // Arrange: a text on which the scanner fails before it has settled the first tokens
        Assert.NotNull(SourceDocument.Create(Map(text)).Tokens.Failure);

        // Act: check with the defaults
        var findings = Check(text);

        // Assert: nothing is reported and nothing is thrown
        Assert.Empty(findings);
    }

    /// <summary>
    ///     Validates that the defaults forbid nothing.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Create_NoOptions_UsesDefaults()
    {
        // Arrange: no options

        // Act: create the rule
        var creation = Create();

        // Assert: a rule and no problems; collections are not forbidden
        Assert.Empty(creation.Problems);
        Assert.NotNull(creation.Rule);
        Assert.Empty(Check("{a}\n"));
        Assert.Empty(Check("{}\n"));
    }

    /// <summary>
    ///     Validates that the defaults allow no space inside a collection.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Create_NoOptions_AllowsNoSpaceInside()
    {
        // Arrange: no options

        // Act: check a collection with one space inside each border, with the rule created without options
        var findings = Check("{ a }\n");

        // Assert: both spaces are reported
        Assert.Equal(2, findings.Count);
    }

    /// <summary>
    ///     Validates that the defaults hold an empty collection to the same limit as the other collections.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Create_NoOptions_ChecksEmptyCollectionLikeOthers()
    {
        // Arrange: no options

        // Act: check an empty collection with a space inside and one without
        var withSpace = Check("{ }\n");
        var withoutSpace = Check("{}\n");

        // Assert: the space is reported and the empty collection without it is not
        Assert.Single(withSpace);
        Assert.Empty(withoutSpace);
    }

    /// <summary>
    ///     Validates that forbid accepts true, false, and the word non-empty.
    /// </summary>
    [Theory]
    [InlineData("true")]
    [InlineData("false")]
    [InlineData("non-empty")]
    public void FlowCollectionRule_Create_ForbidValues_AreAccepted(string value)
    {
        // Arrange: a value of the option forbid

        // Act: create the rule
        var creation = Create(Forbid(value));

        // Assert: a rule and no problems
        Assert.Empty(creation.Problems);
        Assert.NotNull(creation.Rule);
    }

    /// <summary>
    ///     Validates that a value of forbid that is not true, false, or non-empty is reported with the option name.
    /// </summary>
    [Theory]
    [InlineData("integer")]
    [InlineData("text")]
    [InlineData("case")]
    [InlineData("quoted")]
    [InlineData("list")]
    public void FlowCollectionRule_Create_ForbidOfWrongValue_ReportsOptionProblem(string kind)
    {
        // Arrange: a value that is not accepted
        OptionValue value = kind switch
        {
            "integer" => OptionValue.Integer(1),
            "text" => OptionValue.Text("empty"),
            "case" => OptionValue.Text("Non-Empty"),
            "quoted" => OptionValue.Text("true"),
            _ => OptionValue.List(["true"])
        };

        // Act: create the rule
        var creation = Create(("forbid", value));

        // Assert: no rule, and one problem that names the option and what is accepted
        Assert.Null(creation.Rule);
        var problem = Assert.Single(creation.Problems);
        Assert.Equal("forbid", problem.OptionName);
        Assert.Equal("option \"forbid\" must be true, false, or non-empty", problem.Message);
    }

    /// <summary>
    ///     Validates that a limit of the wrong kind is reported with the option name and that no rule is created.
    /// </summary>
    [Theory]
    [InlineData("min-spaces-inside", "boolean")]
    [InlineData("min-spaces-inside", "text")]
    [InlineData("min-spaces-inside", "quoted")]
    [InlineData("max-spaces-inside", "list")]
    [InlineData("max-spaces-inside", "boolean")]
    [InlineData("max-spaces-inside", "text")]
    [InlineData("min-spaces-inside-empty", "list")]
    [InlineData("min-spaces-inside-empty", "quoted")]
    [InlineData("max-spaces-inside-empty", "boolean")]
    [InlineData("max-spaces-inside-empty", "text")]
    public void FlowCollectionRule_Create_LimitOfWrongKind_ReportsOptionProblem(string option, string kind)
    {
        // Arrange: a value that is not a whole number
        OptionValue value = kind switch
        {
            "boolean" => OptionValue.Boolean(true),
            "text" => OptionValue.Text("many"),
            "quoted" => OptionValue.Text("1"),
            _ => OptionValue.List(["1"])
        };

        // Act: create the rule
        var creation = Create((option, value));

        // Assert: no rule, and one problem that names the option and what is accepted
        Assert.Null(creation.Rule);
        var problem = Assert.Single(creation.Problems);
        Assert.Equal(option, problem.OptionName);
        Assert.Equal($"option \"{option}\" must be a whole number at least -1", problem.Message);
    }

    /// <summary>
    ///     Validates that a limit below -1 is rejected and that -1 and larger limits are accepted.
    /// </summary>
    [Theory]
    [InlineData("min-spaces-inside", -2, false)]
    [InlineData("min-spaces-inside", -1, true)]
    [InlineData("min-spaces-inside", int.MaxValue, true)]
    [InlineData("max-spaces-inside", -2, false)]
    [InlineData("max-spaces-inside", -1, true)]
    [InlineData("max-spaces-inside", int.MaxValue, true)]
    [InlineData("min-spaces-inside-empty", -2, false)]
    [InlineData("min-spaces-inside-empty", -1, true)]
    [InlineData("min-spaces-inside-empty", int.MaxValue, true)]
    [InlineData("max-spaces-inside-empty", -2, false)]
    [InlineData("max-spaces-inside-empty", -1, true)]
    [InlineData("max-spaces-inside-empty", int.MaxValue, true)]
    public void FlowCollectionRule_Create_LimitRange_RejectsBelowMinusOne(string option, int value, bool accepted)
    {
        // Arrange: a whole number at, below, or above the lower bound

        // Act: create the rule
        var creation = Create(Number(option, value));

        // Assert: accepted from -1, otherwise a problem that names the option
        if (accepted)
        {
            Assert.Empty(creation.Problems);
            Assert.NotNull(creation.Rule);
        }
        else
        {
            Assert.Null(creation.Rule);
            Assert.Equal(option, Assert.Single(creation.Problems).OptionName);
        }
    }

    /// <summary>
    ///     Validates that an unknown option is reported together with invalid ones, and that the message lists the
    ///     options that the rule has.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Create_UnknownAndInvalidOptions_AreReportedTogether()
    {
        // Arrange: an unknown option and two invalid values
        var creation = Create(
            ("max-spaces-after", OptionValue.Integer(1)),
            Number("max-spaces-inside", -5),
            ("forbid", OptionValue.Integer(1)));

        // Act and assert: no rule, and all three options are named
        Assert.Null(creation.Rule);
        Assert.Equal(
            ["forbid", "max-spaces-after", "max-spaces-inside"],
            creation.Problems.Select(p => p.OptionName).Order(StringComparer.Ordinal));
        Assert.Contains(
            "the allowed options are: forbid, min-spaces-inside, max-spaces-inside, min-spaces-inside-empty, max-spaces-inside-empty",
            creation.Problems.First(p => p.OptionName == "max-spaces-after").Message);
    }

    /// <summary>
    ///     Validates that a null document is rejected when the rule is called, not when the findings are read.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Check_NullDocument_ThrowsArgumentNullException()
    {
        // Arrange: a rule with the defaults
        var rule = Create().Rule!;

        // Act and assert: the call throws without enumerating the result
        var exception = Assert.Throws<ArgumentNullException>(() => rule.Check(null!));
        Assert.Equal("document", exception.ParamName);
    }

    /// <summary>
    ///     Analyzes a text, written for flow mappings, with a rule created from the given options.
    /// </summary>
    /// <param name="text">The text, with flow mappings in braces.</param>
    /// <param name="options">The options.</param>
    /// <returns>The fixes.</returns>
    private List<RuleFix> Analyze(string text, params (string Name, OptionValue Value)[] options) =>
        RuleFixing.Analyze(Descriptor, Map(text), options);

    /// <summary>
    ///     Analyzes a text, written for flow mappings, and applies all edits.
    /// </summary>
    /// <param name="text">The text, with flow mappings in braces.</param>
    /// <param name="options">The options.</param>
    /// <returns>The text after the edits, written for the rule under test.</returns>
    private string Fixed(string text, params (string Name, OptionValue Value)[] options) =>
        RuleFixing.Apply(Map(text), Analyze(text, options));

    /// <summary>
    ///     Validates that spaces just inside the collection are deleted by default, with exact edits.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Analyze_SpacesInside_AreDeletedByDefault()
    {
        // Arrange: a collection with one space inside each border
        const string text = "{ a: 1 }\n";

        // Act: analyze with the defaults
        var fixes = Analyze(text);

        // Assert: two findings with a deleting edit each, and the text without the spaces
        Assert.Equal([TooMany, TooMany], fixes.Select(f => f.Finding.Message));
        Assert.Equal([[TextEdit.Delete(1, 2)], [TextEdit.Delete(6, 7)]], fixes.Select(f => f.Edits.ToArray()));
        Assert.Equal(Map("{a: 1}\n"), RuleFixing.Apply(Map(text), fixes));
    }

    /// <summary>
    ///     Validates that the options set the spaces inside: a gap below the minimum grows to the minimum, a gap
    ///     above the maximum shrinks to the maximum, and minus one switches a limit off.
    /// </summary>
    [Theory]
    [InlineData("{a: 1}\n", 1, 1, "{ a: 1 }\n")]
    [InlineData("{   a: 1   }\n", 1, 1, "{ a: 1 }\n")]
    [InlineData("{a: 1}\n", 2, 3, "{  a: 1  }\n")]
    [InlineData("{    a: 1    }\n", 2, 3, "{   a: 1   }\n")]
    [InlineData("{  a: 1  }\n", 1, 3, "{  a: 1  }\n")]
    [InlineData("{ a: 1 }\n", -1, -1, "{ a: 1 }\n")]
    [InlineData("{ a: 1 }\n", 0, -1, "{ a: 1 }\n")]
    [InlineData("{a: 1}\n", 1, -1, "{ a: 1 }\n")]
    [InlineData("{  a: 1  }\n", -1, 0, "{a: 1}\n")]
    [InlineData("{\ta: 1\t}\n", 0, 0, "{a: 1}\n")]
    [InlineData("{a: [1,2]}\n", 1, 1, "{ a: [1,2] }\n")]
    [InlineData("a: {  b: 1  }\n", 1, 1, "a: { b: 1 }\n")]
    public void FlowCollectionRule_Analyze_Options_SetTheTargetSpaces(string text, int minInside, int maxInside, string expected)
    {
        // Arrange: a collection whose inside spaces are around the limits

        // Act: analyze with the limits
        var result = Fixed(text, RuleFixing.Int("min-spaces-inside", minInside), RuleFixing.Int("max-spaces-inside", maxInside));

        // Assert: the text after the edits
        Assert.Equal(Map(expected), result);
    }

    /// <summary>
    ///     Validates that the empty collection has its own options, which fall back to the options for other
    ///     collections when they are minus one.
    /// </summary>
    [Theory]
    [InlineData("{ }\n", -1, -1, 0, 0, "{}\n")]
    [InlineData("{}\n", 1, 1, 0, 0, "{ }\n")]
    [InlineData("{   }\n", 2, 2, 0, 0, "{  }\n")]
    [InlineData("{ }\n", -1, -1, 1, 1, "{ }\n")]
    [InlineData("{  }\n", -1, -1, 1, 1, "{ }\n")]
    [InlineData("{}\n", -1, -1, 1, 1, "{ }\n")]
    [InlineData("{  }\n", 1, 2, 0, 0, "{  }\n")]
    [InlineData("{ a: 1 }\n", 0, 0, 1, 1, "{ a: 1 }\n")]
    public void FlowCollectionRule_Analyze_EmptyCollection_UsesTheEmptyOptions(string text, int minEmpty, int maxEmpty, int minInside, int maxInside, string expected)
    {
        // Arrange: an empty collection with spaces inside it; the options for other collections are given
        // next to the ones for the empty collection

        // Act: analyze with the limits
        var result = Fixed(
            text,
            RuleFixing.Int("min-spaces-inside-empty", minEmpty),
            RuleFixing.Int("max-spaces-inside-empty", maxEmpty),
            RuleFixing.Int("min-spaces-inside", minInside),
            RuleFixing.Int("max-spaces-inside", maxInside));

        // Assert: the text after the edits
        Assert.Equal(Map(expected), result);
    }

    /// <summary>
    ///     Validates that a collection that is forbidden has a finding and no edit, that an empty one is only
    ///     forbidden when everything is, and that an empty one is otherwise checked for spaces.
    /// </summary>
    [Theory]
    [InlineData("{a: 1}\n", "true", true)]
    [InlineData("{}\n", "true", true)]
    [InlineData("{a: 1}\n", "non-empty", true)]
    [InlineData("{ }\n", "non-empty", false)]
    [InlineData("{}\n", "non-empty", false)]
    public void FlowCollectionRule_Analyze_Forbidden_HasNoEdit(string text, string forbid, bool forbidden)
    {
        // Arrange: collections that are forbidden by the option, and one that is not

        // Act: analyze with the option
        var fixes = Analyze(text, Forbid(forbid));

        // Assert: a forbidden collection is reported without an edit; an allowed empty one with spaces gets a fix
        if (forbidden)
        {
            var fix = Assert.Single(fixes);
            Assert.False(fix.IsFixable);
            Assert.Empty(fix.Edits);
        }
        else
        {
            Assert.All(fixes, f => Assert.True(f.IsFixable));
            Assert.Equal(text.Contains(' ', StringComparison.Ordinal) ? 1 : 0, fixes.Count);
        }
    }

    /// <summary>
    ///     Validates that a forbidden collection reports the forbidden finding first, without an edit, whatever
    ///     spaces it has inside.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Analyze_ForbiddenWithSpaces_ReportsTheForbiddenFindingFirstWithoutEdit()
    {
        // Arrange: a collection with spaces inside it
        const string text = "{  a: 1  }\n";

        // Act: analyze with all collections forbidden
        var fixes = Analyze(text, Forbid("true"));

        // Assert: the first finding is the forbidden one and cannot be fixed
        Assert.Equal(Forbidden, fixes[0].Finding.Message);
        Assert.False(fixes[0].IsFixable);
    }

    /// <summary>
    ///     Validates that a collection that spans lines has no fix for the border that is not on the line of the
    ///     content, and that a comment inside does not change what is fixed on the first line.
    /// </summary>
    [Theory]
    [InlineData("{\n  a: 1\n}\n", "{\n  a: 1\n}\n")]
    [InlineData("{ a: 1\n}\n", "{a: 1\n}\n")]
    [InlineData("{ # comment\n  a: 1 }\n", "{ # comment\n  a: 1}\n")]
    [InlineData("{ a: 1,\n  b: 2 }\n", "{a: 1,\n  b: 2}\n")]
    public void FlowCollectionRule_Analyze_MultiLineCollection_IsFixedOnlyWhereTheTokensShareALine(string text, string expected)
    {
        // Arrange: a collection spread over several lines

        // Act: analyze with the defaults
        var result = Fixed(text);

        // Assert: only the spaces next to the content on the same line are removed
        Assert.Equal(Map(expected), result);
    }

    /// <summary>
    ///     Validates that the collections of the other kind inside a collection are not touched by this rule.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Analyze_OtherKindInside_IsNotTouched()
    {
        // Arrange: a collection that contains a collection of the other kind with spaces inside it
        const string text = "{ a: [ 1, 2 ] }\n";

        // Act: analyze with the defaults
        var result = Fixed(text);

        // Assert: only the spaces of this kind are removed
        Assert.Equal(Map("{a: [ 1, 2 ]}\n"), result);
    }

    /// <summary>
    ///     Validates that the fix works end to end for the collections of the rule, with CRLF, several documents,
    ///     and characters outside the basic plane.
    /// </summary>
    [Theory]
    [InlineData("a: { b: 1 }\n", "a: {b: 1}\n")]
    [InlineData("a: { b: 1 }\r\nc: { d: 2 }\r\n", "a: {b: 1}\r\nc: {d: 2}\r\n")]
    [InlineData("a: { b: 1 }\n---\nc: { d: 2 }\n", "a: {b: 1}\n---\nc: {d: 2}\n")]
    [InlineData("a: { }\n", "a: {}\n")]
    [InlineData("- { a: 1 }\n- { b: 2 }\n", "- {a: 1}\n- {b: 2}\n")]
    [InlineData("a: { \U0001F600: 1 }\n", "a: {\U0001F600: 1}\n")]
    [InlineData("a: {\tb: 1\t}\n", "a: {b: 1}\n")]
    [InlineData("a: { b: 1 } # c\n", "a: {b: 1} # c\n")]
    [InlineData("a: \"{ b }\"\n", "a: \"{ b }\"\n")]
    [InlineData("a: |\n  { b }\n", "a: |\n  { b }\n")]
    [InlineData("", "")]
    public void FlowCollectionRule_Fix_SpacesInside_AreRemoved(string text, string expected)
    {
        // Arrange: flow collections in block mappings and sequences, in scalars, and in several documents

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(Map(text), Descriptor.Id);

        // Assert: the spaces inside are gone, and nothing remains
        Assert.Equal(Map(expected), fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
        Assert.Empty(fixedFile.RefusedFixes);
    }

    /// <summary>
    ///     Validates that spaces between a trailing comma and the closing token are removed together with the comma,
    ///     because the rule for commas wants a space after the comma, and the two fixes would undo each other.
    /// </summary>
    [Theory]
    [InlineData("a: {b: 1, }\n", "a: {b: 1}\n")]
    [InlineData("a: {b: 1,   }\n", "a: {b: 1}\n")]
    [InlineData("a: {b: 1, c: 2, }\r\n", "a: {b: 1, c: 2}\r\n")]
    [InlineData("a: [ {b: 1, } ]\n", "a: [ {b: 1} ]\n")]
    [InlineData("a: {b: 1,}\n", "a: {b: 1,}\n")]
    [InlineData("a: {\n  b: 1,\n}\n", "a: {\n  b: 1,\n}\n")]
    public void FlowCollectionRule_Fix_SpacesBehindTrailingComma_RemoveTheCommaToo(string text, string expected)
    {
        // Arrange: a collection with a trailing comma that is followed by spaces, or by nothing, or by a line break

        // Act: fix with only this rule enabled
        var fixedFile = FixSupport.FixOnly(Map(text), Descriptor.Id);

        // Assert: the comma goes with the spaces, and nothing else changes
        Assert.Equal(Map(expected), fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that the space that one space inside wants behind a trailing comma is kept, so that the comma stays.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Fix_OneSpaceInsideAllowed_KeepsTheTrailingComma()
    {
        // Arrange: a collection with a trailing comma and one space inside it

        // Act: fix with one space allowed inside
        var fixedFile = FixSupport.FixOnly(Map("a: { b: 1, }\n"), Descriptor.Id, RuleFixing.Int("min-spaces-inside", 1), RuleFixing.Int("max-spaces-inside", 1));

        // Assert: nothing to fix
        Assert.Equal(Map("a: { b: 1, }\n"), fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that two spaces behind a trailing comma become the one space that is allowed, without removing the comma.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Fix_TooManySpacesBehindTrailingCommaWithOneAllowed_KeepsOneSpaceAndTheComma()
    {
        // Arrange: a collection with a trailing comma and three spaces inside it

        // Act: fix with one space allowed inside
        var fixedFile = FixSupport.FixOnly(Map("a: { b: 1,   }\n"), Descriptor.Id, RuleFixing.Int("min-spaces-inside", 1), RuleFixing.Int("max-spaces-inside", 1));

        // Assert: the replacement of the comma and the gap by one space leaves the collection without its comma
        Assert.Equal(Map("a: { b: 1 }\n"), fixedFile.FixedText);
    }

    /// <summary>
    ///     Validates that the options are honored by the fix end to end.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Fix_Options_AreHonored()
    {
        // Arrange: a collection that has no spaces inside it, and an empty one
        const string text = "a: {b: 1}\nc: {}\n";

        // Act: fix with one space inside and one inside an empty collection
        var fixedFile = FixSupport.FixOnly(
            Map(text),
            Descriptor.Id,
            RuleFixing.Int("min-spaces-inside", 1),
            RuleFixing.Int("max-spaces-inside", 1),
            RuleFixing.Int("min-spaces-inside-empty", 1),
            RuleFixing.Int("max-spaces-inside-empty", 1));

        // Assert: both have one space inside
        Assert.Equal(Map("a: { b: 1 }\nc: { }\n"), fixedFile.FixedText);
        Assert.Empty(fixedFile.RemainingProblems);
    }

    /// <summary>
    ///     Validates that a forbidden collection stays, and that its problem remains and is not marked as fixable.
    /// </summary>
    [Theory]
    [InlineData("a: {b: 1}\n", "true")]
    [InlineData("a: {}\n", "true")]
    [InlineData("a: {b: 1}\n", "non-empty")]
    public void FlowCollectionRule_Fix_Forbidden_StaysAndRemainsAsUnfixableProblem(string text, string forbid)
    {
        // Arrange: a collection that the option forbids

        // Act: fix with the option
        var fixedFile = FixSupport.FixOnly(Map(text), Descriptor.Id, Forbid(forbid));

        // Assert: unchanged, and the problem is reported as not fixable
        Assert.Equal(Map(text), fixedFile.FixedText);
        var problem = Assert.Single(fixedFile.RemainingProblems);
        Assert.Equal(Descriptor.Id, problem.RuleId);
        Assert.False(problem.Fixable);
    }

    /// <summary>
    ///     Validates that a rule disabled by a directive and a document with a syntax error are not changed.
    /// </summary>
    [Theory]
    [InlineData("# yamllint disable rule:braces rule:brackets\na: { b: 1 }\n")]
    [InlineData("a: { b: 1\n")]
    public void FlowCollectionRule_Fix_DisabledOrSyntaxError_LeavesTheTextUnchanged(string text)
    {
        // Arrange: a region where the rule is disabled, or a syntax error

        // Act: fix
        var fixedFile = FixSupport.FixOnly(Map(text), Descriptor.Id);

        // Assert: unchanged
        Assert.Equal(Map(text), fixedFile.FixedText);
    }

    /// <summary>
    ///     Validates the contract of a fixable rule: layout phase, no relaxation, and null arguments rejected.
    /// </summary>
    [Fact]
    public void FlowCollectionRule_Analyze_Contract_PhaseRelaxationAndNullArguments()
    {
        // Arrange: the rule and a document
        var rule = RuleFixing.Create(Descriptor);
        var document = SourceDocument.Create("a: 1\n");

        // Act and assert: phase, relaxation, and the named null arguments
        Assert.Equal(FixPhase.Layout, rule.Phase);
        Assert.Equal(DataRelaxation.None, rule.Relaxation);
        Assert.Equal("document", Assert.Throws<ArgumentNullException>(() => rule.Analyze(null!, FixContext.Default)).ParamName);
        Assert.Equal("context", Assert.Throws<ArgumentNullException>(() => rule.Analyze(document, null!)).ParamName);
    }
}
